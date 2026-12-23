using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Features.Catalog;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

public sealed class PaymentStatusReportTests
{
    private const string EndToEndId = "E9999901012341234123412345678900";

    private static readonly XNamespace Ns = "https://www.bcb.gov.br/pi/pacs.002/1.18";
    private static readonly DateTime UtcNow = new(2026, 12, 21, 18, 0, 0, 250, DateTimeKind.Utc);

    [Fact]
    public void Read_Should_ReadTheAcceptanceOfTheReceiver()
    {
        // Act
        PaymentStatusReportMessage message = PaymentStatusReport.Read(Examples.Read("pacs.002_PSP_1_msg.xml"));

        // Assert
        message.SenderIspb.Value.ShouldBe("99999010");
        message.MessageId.ShouldStartWith("M");
        PaymentStatusEntry entry = message.Entries.Single();
        entry.EndToEndId.ShouldBe(EndToEndId);
        entry.Status.ShouldBe(TransactionStatus.AcceptedByReceiver);
        entry.Reason.ShouldBeNull();
    }

    [Fact]
    public void Read_Should_ReadTheReasonOfARejection()
    {
        // Act
        PaymentStatusEntry entry = PaymentStatusReport.Read(Examples.Read("pacs.002_ERRO_1_msg.xml")).Entries.Single();

        // Assert
        entry.Status.ShouldBe(TransactionStatus.Rejected);
        entry.Reason.ShouldBe(PaymentRejectionReason.SettlementTimeout);
        entry.AdditionalInformation.ShouldBe("Informações complementares sobre o motivo do status");
    }

    [Fact]
    public void Create_Should_InformTheSettlement()
    {
        // Act
        byte[] content = PaymentStatusReport.Create(
            Ispb.Create("99999020").Value,
            new PaymentStatusEntry(EndToEndId, TransactionStatus.SettledForReceiver, SettledAtUtc: UtcNow, AccountingDate: new DateOnly(2026, 12, 21)),
            UtcNow);

        // Assert
        Validator().Validate(content, Ispb.Create("00038166").Value).Rejection.ShouldBeNull();

        XDocument report = XDocument.Load(new MemoryStream(content));
        report.Root!.Element(Ns + "AppHdr")!.Element(Ns + "To")!.Descendants(Ns + "Id").Single().Value.ShouldBe("99999020");
        report.Descendants(Ns + "OrgnlInstrId").Single().Value.ShouldBe(EndToEndId);
        report.Descendants(Ns + "OrgnlEndToEndId").Single().Value.ShouldBe(EndToEndId);
        report.Descendants(Ns + "TxSts").Single().Value.ShouldBe("ACCC");
        report.Descendants(Ns + "DtTm").Single().Value.ShouldBe("2026-12-21T18:00:00.250Z");
        report.Descendants(Ns + "IntrBkSttlmDt").Single().Value.ShouldBe("2026-12-21");
        report.Descendants(Ns + "StsRsnInf").ShouldBeEmpty();
    }

    [Fact]
    public void Create_Should_InformTheRejectionWithItsReason()
    {
        // Act
        byte[] content = PaymentStatusReport.Create(
            Ispb.Create("99999010").Value,
            new PaymentStatusEntry(EndToEndId, TransactionStatus.Rejected, PaymentRejectionReason.InsufficientFunds, new string('x', 200)),
            UtcNow);

        // Assert
        Validator().Validate(content, Ispb.Create("00038166").Value).Rejection.ShouldBeNull();

        XDocument report = XDocument.Load(new MemoryStream(content));
        report.Descendants(Ns + "TxSts").Single().Value.ShouldBe("RJCT");
        report.Descendants(Ns + "Cd").Single().Value.ShouldBe("AM04");
        report.Descendants(Ns + "AddtlInf").Single().Value.Length.ShouldBe(105);
        report.Descendants(Ns + "FctvIntrBkSttlmDt").ShouldBeEmpty();
    }

    [Fact]
    public void Create_Should_LeaveTheReasonOut_WhenTheReceiverGaveNone()
    {
        // Act
        byte[] content = PaymentStatusReport.Create(Ispb.Create("99999010").Value, new PaymentStatusEntry(EndToEndId, TransactionStatus.Rejected), UtcNow);

        // Assert
        Validator().Validate(content, Ispb.Create("00038166").Value).Rejection.ShouldBeNull();
        XDocument.Load(new MemoryStream(content)).Descendants(Ns + "StsRsnInf").ShouldBeEmpty();
    }

    [Fact]
    public void Answer_Should_GoFromTheReceiverToTheSpi()
    {
        // Arrange
        Ispb receiver = Ispb.Create("99999020").Value;
        var entry = new PaymentStatusEntry(EndToEndId, TransactionStatus.Rejected, PaymentRejectionReason.InvalidReceiverAccount);

        // Act
        byte[] content = PaymentStatusReport.Answer(receiver, entry, UtcNow);

        // Assert
        Validator().Validate(content, receiver).Rejection.ShouldBeNull();

        PaymentStatusReportMessage message = PaymentStatusReport.Read(content);
        message.SenderIspb.ShouldBe(receiver);
        message.MessageId.ShouldStartWith("M99999020");
        message.Entries.Single().ShouldBe(entry);

        XDocument report = XDocument.Load(new MemoryStream(content));
        report.Root!.Element(Ns + "AppHdr")!.Element(Ns + "To")!.Descendants(Ns + "Id").Single().Value.ShouldBe("00038166");
    }

    private static MessageValidator Validator() =>
        new(new MessageSchemas(), Options.Create(new CatalogOptions { In = [MessageDefinitions.Pacs002] }));
}
