using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.IntegrationTests.Payments;

public sealed class PaymentCycleTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Payer = "99999010";
    private const string Receiver = "99999020";
    private const string Spi = "00038166";

    private static readonly XNamespace Pacs008 = "https://www.bcb.gov.br/pi/pacs.008/1.16";
    private static readonly XNamespace Pacs002 = "https://www.bcb.gov.br/pi/pacs.002/1.18";
    private static readonly XNamespace Admi002 = "https://www.bcb.gov.br/pi/admi.002/1.5";

    [Fact]
    public async Task Order_Should_BlockTheAmountAndForwardItToTheReceiver()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 150m));

        // Assert
        Payment payment = await GetPaymentAsync(endToEndId);
        payment.Status.ShouldBe(PaymentStatus.AwaitingReceiver);
        (await GetAccountAsync(Payer)).BlockedAmount.ShouldBe(150m);

        XDocument forwarded = (await ReceivedByAsync(Receiver)).Single();
        forwarded.Root!.Name.Namespace.ShouldBe(Pacs008);
        Sender(forwarded).ShouldBe(Spi);
        forwarded.Descendants(Pacs008 + "EndToEndId").Single().Value.ShouldBe(endToEndId);
        (await ReceivedByAsync(Payer)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Acceptance_Should_SettleAndConfirmToBothParticipants()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = await InitiateAsync(150m);

        // Act
        await SendAsync(Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.Settled);

        PiAccount payer = await GetAccountAsync(Payer);
        payer.Balance.ShouldBe(850m);
        payer.BlockedAmount.ShouldBe(0m);
        (await GetAccountAsync(Receiver)).Balance.ShouldBe(150m);

        XDocument toReceiver = (await ReceivedByAsync(Receiver)).Single();
        toReceiver.Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("ACCC");
        toReceiver.Descendants(Pacs002 + "OrgnlEndToEndId").Single().Value.ShouldBe(endToEndId);
        toReceiver.Descendants(Pacs002 + "IntrBkSttlmDt").ShouldHaveSingleItem();

        XDocument toPayer = (await ReceivedByAsync(Payer)).Single();
        toPayer.Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("ACSC");
        toPayer.Descendants(Pacs002 + "DtTm").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Rejection_Should_ReleaseTheAmountAndTellBothParticipants()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = await InitiateAsync(150m);

        // Act
        await SendAsync(Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "RJCT", "AC07"));

        // Assert
        Payment payment = await GetPaymentAsync(endToEndId);
        payment.Status.ShouldBe(PaymentStatus.RejectedByReceiver);
        payment.RejectionReason.ShouldBe(PaymentRejectionReason.ClosedReceiverAccount);

        PiAccount payer = await GetAccountAsync(Payer);
        payer.Balance.ShouldBe(1000m);
        payer.BlockedAmount.ShouldBe(0m);

        XDocument toPayer = (await ReceivedByAsync(Payer)).Single();
        toPayer.Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("RJCT");
        toPayer.Descendants(Pacs002 + "Cd").Single().Value.ShouldBe("AC07");
        toPayer.Descendants(Pacs002 + "AddtlInf").Single().Value.ShouldBe("Conta do recebedor encerrada");

        (await ReceivedByAsync(Receiver)).Single().Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("RJCT");
    }

    [Theory]
    [InlineData(100, Receiver, "AM04")]
    [InlineData(1000, "99999030", "RC10")]
    [InlineData(1000, Payer, "AG12")]
    public async Task Order_Should_BeRejectedBySpi_WhenItBreaksARule(decimal payerBalance, string receiver, string reason)
    {
        // Arrange
        await OpenAccountsAsync(payerBalance);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, receiver, 150m));

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.Rejected);
        (await GetAccountAsync(Payer)).BlockedAmount.ShouldBe(0m);

        XDocument toPayer = (await ReceivedByAsync(Payer)).Single();
        toPayer.Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("RJCT");
        toPayer.Descendants(Pacs002 + "Cd").Single().Value.ShouldBe(reason);
        (await ReceivedByAsync(Receiver)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Order_Should_BeRejected_WhenThePayerAgentIsNotTheSender()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = PaymentMessages.NewEndToEndId(Receiver);

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Receiver, Payer, 150m));

        // Assert
        XDocument toSender = (await ReceivedByAsync(Payer)).Single();
        toSender.Descendants(Pacs002 + "Cd").Single().Value.ShouldBe("AGNT");
    }

    [Fact]
    public async Task Order_Should_BeRejected_WhenTheIdentifierIsTooOld()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer, DateTime.UtcNow.AddHours(-13));

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 150m));

        // Assert
        (await ReceivedByAsync(Payer)).Single().Descendants(Pacs002 + "Cd").Single().Value.ShouldBe("FF08");
    }

    [Fact]
    public async Task Order_Should_BeRejected_WhenTheNumberOfTransactionsDoesNotMatch()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 150m, declaredTransactions: 2));

        // Assert
        (await ReceivedByAsync(Payer)).Single().Descendants(Pacs002 + "Cd").Single().Value.ShouldBe("AM18");
        (await WithDbContextAsync(db => db.Payments.AnyAsync())).ShouldBeFalse();
    }

    [Fact]
    public async Task RepeatedOrder_Should_GetTheResponseAlreadySent()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 100m);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 150m));

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 150m));

        // Assert
        (await WithDbContextAsync(db => db.Payments.CountAsync())).ShouldBe(1);
        List<XDocument> toPayer = await ReceivedByAsync(Payer);
        toPayer.Count.ShouldBe(2);
        toPayer.ShouldAllBe(m => m.Descendants(Pacs002 + "Cd").Single().Value == "AM04");
    }

    [Fact]
    public async Task RepeatedOrder_Should_ReportAnError_WhenTheContentIsDifferent()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = await InitiateAsync(150m);

        // Act
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 200m));

        // Assert
        XDocument admi002 = (await ReceivedByAsync(Payer)).Single();
        admi002.Descendants(Admi002 + "RjctgPtyRsn").Single().Value.ShouldBe("Erro no processamento do SPI");
        admi002.Descendants(Admi002 + "AddtlData").Single().Value.ShouldBe($"EndToEndId={endToEndId}");
        (await GetAccountAsync(Payer)).BlockedAmount.ShouldBe(150m);
    }

    [Fact]
    public async Task StatusReport_Should_ReportAnError_WhenThereIsNoPayment()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);

        // Act
        await SendAsync(Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));

        // Assert
        XDocument admi002 = (await ReceivedByAsync(Receiver)).Single();
        admi002.Descendants(Admi002 + "AddtlData").Single().Value.ShouldBe($"EndToEndId={endToEndId}");
    }

    [Fact]
    public async Task StatusReport_Should_ReportAnError_WhenItDoesNotComeFromTheReceiver()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = await InitiateAsync(150m);

        // Act
        await SendAsync(Payer, PaymentMessages.StatusReport(Payer, endToEndId, "ACSP"));

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.AwaitingReceiver);
        (await ReceivedByAsync(Payer)).Single().Root!.Name.Namespace.ShouldBe(Admi002);
    }

    [Fact]
    public async Task RepeatedAcceptance_Should_ConfirmAgainToTheReceiverOnly()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = await InitiateAsync(150m);
        await SendAsync(Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));
        await ClearOutboundAsync();

        // Act
        await SendAsync(Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));

        // Assert
        (await ReceivedByAsync(Receiver)).Single().Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("ACCC");
        (await ReceivedByAsync(Payer)).ShouldBeEmpty();
        (await GetAccountAsync(Receiver)).Balance.ShouldBe(150m);
    }

    [Fact]
    public async Task Notices_Should_RecordTheMessageDefinition()
    {
        // Arrange
        await OpenAccountsAsync(payerBalance: 1000m);
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, 150m));

        // Act
        await SendAsync(Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));

        // Assert
        List<string?> definitions = await WithDbContextAsync(db => db.OutboundMessages
            .AsNoTracking()
            .OrderBy(m => m.Sequence)
            .Select(m => m.Definition)
            .ToListAsync());

        definitions.ShouldBe(["pacs.008.spi.1.16", "pacs.002.spi.1.18", "pacs.002.spi.1.18"], ignoreOrder: true);
    }

    private async Task<string> InitiateAsync(decimal amount)
    {
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);
        await SendAsync(Payer, PaymentMessages.CreditTransfer(Payer, endToEndId, Payer, Receiver, amount));
        await ClearOutboundAsync();

        return endToEndId;
    }

    private Task OpenAccountsAsync(decimal payerBalance) =>
        WithDbContextAsync(db =>
        {
            db.PiAccounts.Add(PiAccount.Open(Participant(Payer), payerBalance, active: true, DateTime.UtcNow));
            db.PiAccounts.Add(PiAccount.Open(Participant(Receiver), 0m, active: true, DateTime.UtcNow));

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

    private async Task<List<XDocument>> ReceivedByAsync(string ispb)
    {
        List<OutboundMessage> messages = await WithDbContextAsync(db => db.OutboundMessages
            .AsNoTracking()
            .Where(m => m.Ispb == Participant(ispb))
            .OrderBy(m => m.Sequence)
            .ToListAsync());

        return messages.Select(m => XDocument.Load(new MemoryStream(m.Content))).ToList();
    }

    private Task ClearOutboundAsync() =>
        WithDbContextAsync(db => db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE bacen.outbound_messages;"));

    private static string Sender(XDocument document)
    {
        XNamespace ns = document.Root!.Name.Namespace;

        return document.Root.Element(ns + "AppHdr")!.Element(ns + "Fr")!.Descendants(ns + "Id").Single().Value;
    }
}
