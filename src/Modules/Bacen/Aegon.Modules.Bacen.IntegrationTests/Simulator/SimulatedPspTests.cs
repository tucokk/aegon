using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.IntegrationTests.Payments;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.IntegrationTests.Simulator;

public sealed class SimulatedPspTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Aegon = "99999010";
    private const string Psp = IntegrationTestWebAppFactory.SimulatedPspIspb;

    // A rejection rule of modules.bacen.json
    private const string RefusedAccount = "999001";

    private static readonly XNamespace Pacs008 = "https://www.bcb.gov.br/pi/pacs.008/1.16";
    private static readonly XNamespace Pacs002 = "https://www.bcb.gov.br/pi/pacs.002/1.18";

    [Fact]
    public async Task Psp_Should_AcceptTheOrder_WhenNoRuleRefusesTheAccount()
    {
        // Arrange
        await OpenAccountsAsync(aegonBalance: 1000m, pspBalance: 0m);
        string endToEndId = PaymentMessages.NewEndToEndId(Aegon);

        // Act
        await SendAsync(Aegon, PaymentMessages.CreditTransfer(Aegon, endToEndId, Aegon, Psp, 150m));

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.Settled);
        (await GetAccountAsync(Psp)).Balance.ShouldBe(150m);
        (await ReceivedByAsync(Aegon)).Single().Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("ACSC");

        List<OutboundMessage> toPsp = await OutboundOfAsync(Psp);
        toPsp.Select(m => m.Definition).ShouldBe(["pacs.008.spi.1.16", "pacs.002.spi.1.18"]);
        toPsp.ShouldAllBe(m => m.Status == OutboundMessageStatus.Read);
    }

    [Fact]
    public async Task Psp_Should_RefuseTheOrder_WhenARuleMatchesTheAccount()
    {
        // Arrange
        await OpenAccountsAsync(aegonBalance: 1000m, pspBalance: 0m);
        string endToEndId = PaymentMessages.NewEndToEndId(Aegon);

        // Act
        await SendAsync(Aegon, PaymentMessages.CreditTransfer(Aegon, endToEndId, Aegon, Psp, 150m, receiverAccount: RefusedAccount));

        // Assert
        Payment payment = await GetPaymentAsync(endToEndId);
        payment.Status.ShouldBe(PaymentStatus.RejectedByReceiver);
        payment.RejectionReason.ShouldBe(PaymentRejectionReason.InvalidReceiverAccount);

        PiAccount aegon = await GetAccountAsync(Aegon);
        aegon.Balance.ShouldBe(1000m);
        aegon.BlockedAmount.ShouldBe(0m);

        XDocument toAegon = (await ReceivedByAsync(Aegon)).Single();
        toAegon.Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("RJCT");
        toAegon.Descendants(Pacs002 + "Cd").Single().Value.ShouldBe("AC03");
    }

    [Fact]
    public async Task Psp_Should_LeaveTheMessagesOfOtherParticipantsUnread()
    {
        // Arrange
        await OpenAccountsAsync(aegonBalance: 1000m, pspBalance: 0m);

        // Act
        await SendAsync(Aegon, PaymentMessages.CreditTransfer(Aegon, PaymentMessages.NewEndToEndId(Aegon), Aegon, Psp, 150m));

        // Assert
        (await OutboundOfAsync(Aegon)).Single().Status.ShouldBe(OutboundMessageStatus.Pending);
    }

    [Fact]
    public async Task InitiatePayment_Should_SendTheOrderToTheReceiver()
    {
        // Arrange
        await OpenAccountsAsync(aegonBalance: 0m, pspBalance: 1000m);

        // Act
        HttpResponseMessage response = await IcomClient.PostAsJsonAsync("api/v1/simulator/psp/payments", PaymentRequest(250.75m));
        await RunProcessOutboxJobUntilIdleAsync();

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        InitiatedPayment initiated = (await response.Content.ReadFromJsonAsync<InitiatedPayment>())!;
        initiated.EndToEndIdentifier.ShouldStartWith($"E{Psp}");

        (await GetPaymentAsync(initiated.EndToEndIdentifier)).Status.ShouldBe(PaymentStatus.AwaitingReceiver);
        (await GetAccountAsync(Psp)).BlockedAmount.ShouldBe(250.75m);

        XDocument toAegon = (await ReceivedByAsync(Aegon)).Single();
        toAegon.Descendants(Pacs008 + "EndToEndId").Single().Value.ShouldBe(initiated.EndToEndIdentifier);
        toAegon.Descendants(Pacs008 + "CdtrAcct").Descendants(Pacs008 + "Id").Last().Value.ShouldBe("123456");
        toAegon.Descendants(Pacs008 + "Nm").Single().Value.ShouldBe("Fulano da Silva");
    }

    [Fact]
    public async Task InitiatePayment_Should_BeSettled_WhenTheReceiverAccepts()
    {
        // Arrange
        await OpenAccountsAsync(aegonBalance: 0m, pspBalance: 1000m);
        HttpResponseMessage response = await IcomClient.PostAsJsonAsync("api/v1/simulator/psp/payments", PaymentRequest(250.75m));
        string endToEndId = (await response.Content.ReadFromJsonAsync<InitiatedPayment>())!.EndToEndIdentifier;
        await RunProcessOutboxJobUntilIdleAsync();

        // Act
        await SendAsync(Aegon, PaymentMessages.StatusReport(Aegon, endToEndId, "ACSP"));

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.Settled);
        (await GetAccountAsync(Aegon)).Balance.ShouldBe(250.75m);
        (await GetAccountAsync(Psp)).Balance.ShouldBe(749.25m);

        OutboundMessage settlement = (await OutboundOfAsync(Psp)).Single();
        settlement.Definition.ShouldBe("pacs.002.spi.1.18");
        settlement.Status.ShouldBe(OutboundMessageStatus.Read);
    }

    [Theory]
    [InlineData(0, "123456", "Checking")]
    [InlineData(10.001, "123456", "Checking")]
    [InlineData(10, "conta-1", "Checking")]
    [InlineData(10, "123456", "Salary")]
    public async Task InitiatePayment_Should_Return400_WhenTheRequestIsInvalid(decimal amount, string account, string accountType)
    {
        // Act
        HttpResponseMessage response = await IcomClient.PostAsJsonAsync("api/v1/simulator/psp/payments", new
        {
            amount,
            receiver = new { ispb = Aegon, document = "12345678901", account, accountType }
        });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await WithDbContextAsync(db => db.InboundMessages.AnyAsync())).ShouldBeFalse();
    }

    private static object PaymentRequest(decimal amount) => new
    {
        amount,
        receiver = new { ispb = Aegon, document = "12345678901", agency = "0001", account = "123456", accountType = "Checking" },
        description = "Pagamento de teste"
    };

    private Task OpenAccountsAsync(decimal aegonBalance, decimal pspBalance) =>
        WithDbContextAsync(db =>
        {
            db.PiAccounts.Add(PiAccount.Open(Participant(Aegon), aegonBalance, active: true, DateTime.UtcNow));
            db.PiAccounts.Add(PiAccount.Open(Participant(Psp), pspBalance, active: true, DateTime.UtcNow));

            return db.SaveChangesAsync();
        });

    private async Task SendAsync(string ispb, string content)
    {
        var body = new StringContent(content, Encoding.UTF8);
        body.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");

        HttpResponseMessage response = await IcomClient.PostAsync($"api/v1/in/{ispb}/msgs", body);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        await RunProcessOutboxJobUntilIdleAsync();
    }

    private Task<Payment> GetPaymentAsync(string endToEndId) =>
        WithDbContextAsync(db => db.Payments
            .AsNoTracking()
            .SingleAsync(p => p.EndToEndIdentifier == EndToEndIdentifier.Create(endToEndId).Value));

    private Task<PiAccount> GetAccountAsync(string ispb) =>
        WithDbContextAsync(db => db.PiAccounts.AsNoTracking().SingleAsync(a => a.Ispb == Participant(ispb)));

    private Task<List<OutboundMessage>> OutboundOfAsync(string ispb) =>
        WithDbContextAsync(db => db.OutboundMessages
            .AsNoTracking()
            .Where(m => m.Ispb == Participant(ispb))
            .OrderBy(m => m.Sequence)
            .ToListAsync());

    private async Task<List<XDocument>> ReceivedByAsync(string ispb) =>
        (await OutboundOfAsync(ispb)).Select(m => XDocument.Load(new MemoryStream(m.Content))).ToList();

    private sealed record InitiatedPayment(string EndToEndIdentifier, string ResourceId);
}
