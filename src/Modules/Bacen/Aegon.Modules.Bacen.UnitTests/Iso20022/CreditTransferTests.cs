using System.Xml.Linq;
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
            transaction.OriginalInstruction);

        return Payment.Initiate(
            order,
            PiAccount.Open(transaction.PayerIspb, 10_000m, active: true, utcNow),
            PiAccount.Open(transaction.ReceiverIspb, 0m, active: true, utcNow),
            utcNow);
    }

    private static MessageValidator Validator() =>
        new(new MessageSchemas(), Options.Create(new CatalogOptions { In = [MessageDefinitions.Pacs008] }));
}
