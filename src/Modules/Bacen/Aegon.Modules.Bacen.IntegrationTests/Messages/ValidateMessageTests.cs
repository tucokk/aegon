using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.IntegrationTests.Messages;

public sealed class ValidateMessageTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Ispb = "99999010";
    private const string MsgId = "M0003816612345678901234567890123";

    private static readonly XNamespace Admi = "https://www.bcb.gov.br/pi/admi.002/1.5";

    [Fact]
    public async Task Validate_Should_AcceptAValidMessage_WithoutAnAdmi002()
    {
        // Arrange
        string resourceId = await SendAsync(Pacs008(fr: Ispb));

        // Act
        await RunProcessOutboxJobUntilIdleAsync();

        // Assert
        (await GetInboundAsync(resourceId)).Status.ShouldBe(InboundMessageStatus.Accepted);
        (await GetOutboundAsync())
            .Select(m => XDocument.Load(new MemoryStream(m.Content)).Root!.Name.Namespace)
            .ShouldNotContain(Admi);
    }

    [Fact]
    public async Task Validate_Should_AnswerWithTheResourceId_WhenTheXmlIsMalformed()
    {
        // Arrange
        string resourceId = await SendAsync("<Envelope><AppHdr></Envelope>");

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        (await GetInboundAsync(resourceId)).Status.ShouldBe(InboundMessageStatus.Rejected);

        XDocument admi002 = await SingleAdmi002Async();
        admi002.Descendants(Admi + "Ref").Single().Value.ShouldBe($"R{resourceId}");
        admi002.Descendants(Admi + "RjctgPtyRsn").Single().Value.ShouldBe("XML inválido");
        admi002.Root!.Element(Admi + "AppHdr")!.Element(Admi + "To")!.Descendants(Admi + "Id").Single().Value.ShouldBe(Ispb);
    }

    [Fact]
    public async Task Validate_Should_AnswerWithTheResourceId_WhenTheVersionIsNotInTheCatalog()
    {
        // Arrange
        string content = Pacs008(fr: Ispb).Replace("pacs.008/1.16", "pacs.008/1.15");
        string resourceId = await SendAsync(content);

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        XDocument admi002 = await SingleAdmi002Async();
        admi002.Descendants(Admi + "Ref").Single().Value.ShouldBe($"R{resourceId}");
        admi002.Descendants(Admi + "RjctgPtyRsn").Single().Value.ShouldBe("Versão de mensagem não aceita");
    }

    [Fact]
    public async Task Validate_Should_AnswerWithTheMsgId_WhenTheXsdFails()
    {
        // Arrange
        await SendAsync(Pacs008(fr: Ispb).Replace("<NbOfTxs>1</NbOfTxs>", "<NbOfTxs>one</NbOfTxs>"));

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        XDocument admi002 = await SingleAdmi002Async();
        admi002.Descendants(Admi + "Ref").Single().Value.ShouldBe(MsgId);
        admi002.Descendants(Admi + "ErrLctn").Single().Value.ShouldBe("NbOfTxs");
    }

    [Fact]
    public async Task Validate_Should_AnswerTheIspbOfTheRequest_WhenTheSenderIsWrong()
    {
        // Arrange
        string resourceId = await SendAsync(Pacs008(fr: "99999020"));

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        (await GetInboundAsync(resourceId)).Status.ShouldBe(InboundMessageStatus.Rejected);

        OutboundMessage answer = (await GetOutboundAsync()).Single();
        answer.Ispb.Value.ShouldBe(Ispb);
        XDocument admi002 = XDocument.Load(new MemoryStream(answer.Content));
        admi002.Descendants(Admi + "Ref").Single().Value.ShouldBe(MsgId);
        admi002.Descendants(Admi + "RjctgPtyRsn").Single().Value.ShouldBe("Remetente incorreto");
    }

    [Fact]
    public async Task Validate_Should_NotAnswerAnAdmi002()
    {
        // Arrange
        string resourceId = await SendAsync(Example("admi.002_SPI_R_msg.xml", fr: "99999020"));

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        (await GetInboundAsync(resourceId)).Status.ShouldBe(InboundMessageStatus.Rejected);
        (await GetOutboundAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Validate_Should_DeliverTheAdmi002OnTheOutputStream()
    {
        // Arrange
        string resourceId = await SendAsync("not xml");
        await RunProcessOutboxJobAsync();

        // Act
        HttpResponseMessage response = await IcomClient.GetAsync($"api/v1/out/{Ispb}/stream/start");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        XDocument admi002 = XDocument.Parse(await response.Content.ReadAsStringAsync());
        admi002.Descendants(Admi + "Ref").Single().Value.ShouldBe($"R{resourceId}");
    }

    private async Task<string> SendAsync(string content)
    {
        var body = new StringContent(content, Encoding.UTF8);
        body.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");

        HttpResponseMessage response = await IcomClient.PostAsync($"api/v1/in/{Ispb}/msgs", body);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return response.Headers.GetValues("PI-ResourceId").Single();
    }

    private static string Pacs008(string fr) => Example("pacs.008_CONTA_1_msg.xml", fr);

    // Official examples of the 5.13.2 package, sent as if by the PSP: the sender becomes the given ISPB
    private static string Example(string name, string fr)
    {
        XDocument document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Messages", "Examples", name));
        XNamespace ns = document.Root!.Name.Namespace;
        document.Root.Element(ns + "AppHdr")!.Element(ns + "Fr")!.Descendants(ns + "Id").Single().Value = fr;

        return document.ToString();
    }

    private Task<InboundMessage> GetInboundAsync(string resourceId) =>
        WithDbContextAsync(db => db.InboundMessages.AsNoTracking().SingleAsync(m => m.ResourceId == ResourceId.Create(resourceId).Value));

    private Task<List<OutboundMessage>> GetOutboundAsync() =>
        WithDbContextAsync(db => db.OutboundMessages.AsNoTracking().ToListAsync());

    private async Task<XDocument> SingleAdmi002Async()
    {
        OutboundMessage answer = (await GetOutboundAsync()).Single();
        answer.Ispb.Value.ShouldBe(Ispb);

        return XDocument.Load(new MemoryStream(answer.Content));
    }
}
