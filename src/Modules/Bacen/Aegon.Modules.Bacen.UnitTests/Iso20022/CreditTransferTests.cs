using System.Xml.Linq;
using Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Features.Catalog;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

public sealed class CreditTransferTests
{
    private static readonly XNamespace Ns = "https://www.bcb.gov.br/pi/pacs.008/1.16";

    [Fact]
    public void Read_Should_ReadTheOrderOfTheOfficialExample()
    {
        // Act
        CreditTransferMessage message = CreditTransfer.Read(Examples.Read("pacs.008_CONTA_1_msg.xml"));

        // Assert
        message.MessageId.ShouldBe("M0003816612345678901234567890123");
        message.SenderIspb.Value.ShouldBe("00038166");
        message.DeclaredTransactions.ShouldBe(1);

        CreditTransferTransaction transaction = message.Transactions.Single();
        transaction.EndToEndId.ShouldBe("E9999901012341234123412345678900");
        transaction.PayerIspb.Value.ShouldBe("10000000");
        transaction.ReceiverIspb.Value.ShouldBe("20000000");
        transaction.Amount.ShouldBe(1000.00m);
        transaction.ReceiverAccount.ShouldBe(new CreditTransferAccount("600000", "4000"));
        transaction.Priority.ShouldBe(PaymentPriority.High);
        transaction.ServiceLevel.ShouldBe(PaymentServiceLevel.Instant);
        XElement.Parse(transaction.OriginalInstruction.Content).Name.ShouldBe(Ns + "CdtTrfTxInf");
        transaction.OriginalInstruction.Hash.Length.ShouldBe(64);
    }

    [Fact]
    public void Read_Should_ReadEveryTransactionOfABatch()
    {
        // Act
        CreditTransferMessage message = CreditTransfer.Read(Examples.Read("pacs.008_CONTA_10_msg.xml"));

        // Assert
        message.DeclaredTransactions.ShouldBe(10);
        message.Transactions.Count.ShouldBe(10);
        message.Transactions.Select(t => t.OriginalInstruction.Hash).Distinct().Count().ShouldBe(10);
    }

    [Fact]
    public void Read_Should_GiveTheSameHash_WhenTheSameTransactionComesInAnotherMessage()
    {
        // Arrange
        XDocument document = Examples.Load("pacs.008_CONTA_1_msg.xml");
        document.Descendants(Ns + "MsgId").Single().Value = "M9999901099999999999999999999999";
        document.Descendants(Ns + "CreDtTm").Single().Value = "2026-12-21T10:00:00.000Z";

        // Act
        string original = CreditTransfer.Read(Examples.Read("pacs.008_CONTA_1_msg.xml")).Transactions.Single().OriginalInstruction.Hash;
        string resent = CreditTransfer.Read(Examples.ToBytes(document)).Transactions.Single().OriginalInstruction.Hash;

        // Assert
        resent.ShouldBe(original);
    }

    [Fact]
    public void Forward_Should_SendTheSameTransactionToTheReceiverWithTheSpiHeader()
    {
        // Arrange
        CreditTransferTransaction transaction = CreditTransfer.Read(Examples.Read("pacs.008_CONTA_1_msg.xml")).Transactions.Single();
        DateTime utcNow = new(2026, 12, 21, 10, 0, 0, 123, DateTimeKind.Utc);
        Payment payment = PaymentFrom(transaction, utcNow);

        // Act
        byte[] content = CreditTransfer.Forward(payment, utcNow);

        // Assert
        Validator().Validate(content, Ispb.Create("00038166").Value).Rejection.ShouldBeNull();

        XDocument forwarded = XDocument.Load(new MemoryStream(content));
        XElement header = forwarded.Root!.Element(Ns + "AppHdr")!;
        header.Element(Ns + "To")!.Descendants(Ns + "Id").Single().Value.ShouldBe("20000000");
        string messageId = header.Element(Ns + "BizMsgIdr")!.Value;
        messageId.ShouldStartWith("M00038166");
        forwarded.Descendants(Ns + "MsgId").Single().Value.ShouldBe(messageId);
        forwarded.Descendants(Ns + "NbOfTxs").Single().Value.ShouldBe("1");
        forwarded.Descendants(Ns + "CreDtTm").Single().Value.ShouldBe("2026-12-21T10:00:00.123Z");
        XNode.DeepEquals(forwarded.Descendants(Ns + "CdtTrfTxInf").Single(), XElement.Parse(transaction.OriginalInstruction.Content)).ShouldBeTrue();
    }

    [Fact]
    public void Initiate_Should_WriteAManualPixFromThePayer()
    {
        // Arrange
        DateTime utcNow = new(2026, 12, 22, 9, 15, 0, 120, DateTimeKind.Utc);
        Ispb payer = Ispb.Create("99999020").Value;
        var transfer = new OutgoingTransfer(
            EndToEndIdentifier.New(payer, utcNow),
            Ispb.Create("99999010").Value,
            150.5m,
            new UserAccount("70000000000", "3000", "500000", AccountType.Checking, "Fulano da Silva"),
            new UserAccount("12345678000199", null, "123456", AccountType.Payment),
            "Almoço");

        // Act
        byte[] content = CreditTransfer.Initiate(payer, transfer, utcNow);

        // Assert
        Validator().Validate(content, payer).Rejection.ShouldBeNull();

        XDocument order = XDocument.Load(new MemoryStream(content));
        XElement header = order.Root!.Element(Ns + "AppHdr")!;
        header.Element(Ns + "To")!.Descendants(Ns + "Id").Single().Value.ShouldBe("00038166");
        header.Element(Ns + "BizMsgIdr")!.Value.ShouldStartWith("M99999020");
        order.Descendants(Ns + "IntrBkSttlmAmt").Single().Value.ShouldBe("150.50");
        order.Descendants(Ns + "Prtry").Select(p => p.Value).ShouldBe(["PAGPRI", "MANU"]);
        order.Descendants(Ns + "CdtrAcct").Descendants(Ns + "Cd").Single().Value.ShouldBe("TRAN");
        order.Descendants(Ns + "CdtrAcct").Descendants(Ns + "Issr").ShouldBeEmpty();
        order.Descendants(Ns + "Ustrd").Single().Value.ShouldBe("Almoço");

        CreditTransferTransaction read = CreditTransfer.Read(content).Transactions.Single();
        read.EndToEndId.ShouldBe(transfer.EndToEndIdentifier.Value);
        read.PayerIspb.ShouldBe(payer);
        read.ReceiverIspb.Value.ShouldBe("99999010");
        read.ReceiverAccount.ShouldBe(new CreditTransferAccount("123456", null));
    }

    private static Payment PaymentFrom(CreditTransferTransaction transaction, DateTime utcNow)
    {
        var order = new PaymentOrder(
            EndToEndIdentifier.Create("E100000002026122110009abcDEF1234").Value,
            transaction.PayerIspb,
            transaction.PayerIspb,
            transaction.ReceiverIspb,
            transaction.Amount,
            transaction.Priority,
            transaction.ServiceLevel,
            transaction.OriginalInstruction,
            transaction.AcceptedAtUtc);

        return Payment.Initiate(
            order,
            PiAccount.Open(transaction.PayerIspb, 10_000m, active: true, utcNow),
            PiAccount.Open(transaction.ReceiverIspb, 0m, active: true, utcNow),
            utcNow);
    }

    private static MessageValidator Validator() =>
        new(new MessageSchemas(), Options.Create(new CatalogOptions { In = [MessageDefinitions.Pacs008] }));
}
