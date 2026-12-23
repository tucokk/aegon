using System.Globalization;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Xml;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

// pacs.008.spi.1.16 (FIToFICustomerCreditTransfer), with the rules of PACS008.xlsx and HEAD001.xlsx (mensageria 5.13.2)
internal static class CreditTransfer
{
    private static readonly XNamespace Ns = MessageDefinitions.Pacs008Namespace;

    public static CreditTransferMessage Read(byte[] content)
    {
        XElement envelope = XDocument.Load(new MemoryStream(content)).Root!;
        XElement transfer = envelope.Element(Ns + "Document")!.Element(Ns + "FIToFICstmrCdtTrf")!;
        XElement groupHeader = transfer.Element(Ns + "GrpHdr")!;
        XElement paymentType = groupHeader.Element(Ns + "PmtTpInf")!;

        PaymentPriority priority = PaymentCodes.Priority(paymentType.Element(Ns + "InstrPrty")!.Value);
        PaymentServiceLevel serviceLevel = PaymentCodes.ServiceLevel(paymentType.Element(Ns + "SvcLvl")!.Element(Ns + "Prtry")!.Value);

        List<CreditTransferTransaction> transactions = transfer.Elements(Ns + "CdtTrfTxInf")
            .Select(transaction => new CreditTransferTransaction(
                transaction.Element(Ns + "PmtId")!.Element(Ns + "EndToEndId")!.Value,
                MemberId(transaction, "DbtrAgt"),
                MemberId(transaction, "CdtrAgt"),
                decimal.Parse(transaction.Element(Ns + "IntrBkSttlmAmt")!.Value, CultureInfo.InvariantCulture),
                priority,
                serviceLevel,
                OriginalInstruction.From(transaction.ToString(SaveOptions.DisableFormatting))))
            .ToList();

        return new CreditTransferMessage(
            groupHeader.Element(Ns + "MsgId")!.Value,
            Ispb.Create(envelope.Element(Ns + "AppHdr")!.Element(Ns + "Fr")!.Descendants(Ns + "Id").Single().Value).Value,
            int.Parse(groupHeader.Element(Ns + "NbOfTxs")!.Value, CultureInfo.InvariantCulture),
            transactions);
    }

    public static byte[] Forward(Payment payment, DateTime utcNow)
    {
        string messageId = SpiMessageHeader.NewMessageId();

        return XmlDocumentBuilder.Create("Envelope", MessageDefinitions.Pacs008Namespace)
            .Element("AppHdr", header => SpiMessageHeader.Write(header, payment.ReceiverIspb, messageId, MessageDefinitions.Pacs008, utcNow))
            .Element("Document", document => document
                .Element("FIToFICstmrCdtTrf", transfer => transfer
                    .Element("GrpHdr", groupHeader => groupHeader
                        .Element("MsgId", messageId)
                        .Element("CreDtTm", utcNow)
                        .Element("NbOfTxs", "1")
                        .Element("SttlmInf", settlement => settlement.Element("SttlmMtd", "CLRG"))
                        .Element("PmtTpInf", paymentType => paymentType
                            .Element("InstrPrty", PaymentCodes.Code(payment.Priority))
                            .Element("SvcLvl", serviceLevel => serviceLevel.Element("Prtry", PaymentCodes.Code(payment.ServiceLevel)))))
                    .Element(XElement.Parse(payment.OriginalInstruction.Content))))
            .ToBytes();
    }

    private static Ispb MemberId(XElement transaction, string agent) =>
        Ispb.Create(transaction.Element(Ns + agent)!.Descendants(Ns + "MmbId").Single().Value).Value;
}

internal sealed record CreditTransferMessage(
    string MessageId,
    Ispb SenderIspb,
    int DeclaredTransactions,
    IReadOnlyList<CreditTransferTransaction> Transactions);

internal sealed record CreditTransferTransaction(
    string EndToEndId,
    Ispb PayerIspb,
    Ispb ReceiverIspb,
    decimal Amount,
    PaymentPriority Priority,
    PaymentServiceLevel ServiceLevel,
    OriginalInstruction OriginalInstruction);