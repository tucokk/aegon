using System.Globalization;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Xml;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

// pacs.002.spi.1.18 (FIToFIPaymentStatusReport), with the rules of PACS002.xlsx and HEAD001.xlsx (mensageria 5.13.2)
internal static class PaymentStatusReport
{
    private const int MaxAdditionalInformationLength = 105;

    private static readonly XNamespace Ns = MessageDefinitions.Pacs002Namespace;

    public static PaymentStatusReportMessage Read(byte[] content)
    {
        XElement envelope = XDocument.Load(new MemoryStream(content)).Root!;
        XElement report = envelope.Element(Ns + "Document")!.Element(Ns + "FIToFIPmtStsRpt")!;

        List<PaymentStatusEntry> entries =
        [
            .. report.Elements(Ns + "TxInfAndSts")
                .Select(entry =>
                {
                    XElement? reason = entry.Element(Ns + "StsRsnInf");
                    string? code = reason?.Element(Ns + "Rsn")?.Element(Ns + "Cd")?.Value;

                    return new PaymentStatusEntry(
                        entry.Element(Ns + "OrgnlEndToEndId")!.Value,
                        PaymentCodes.Status(entry.Element(Ns + "TxSts")!.Value),
                        code is null ? null : PaymentCodes.Reason(code),
                        reason?.Element(Ns + "AddtlInf")?.Value);
                })
        ];

        return new PaymentStatusReportMessage(
            report.Element(Ns + "GrpHdr")!.Element(Ns + "MsgId")!.Value,
            Ispb.Create(envelope.Element(Ns + "AppHdr")!.Element(Ns + "Fr")!.Descendants(Ns + "Id").Single().Value).Value,
            entries);
    }

    public static byte[] Create(Ispb to, PaymentStatusEntry entry, DateTime utcNow) =>
        Create(SpiMessageHeader.SpiIspb, to, entry, utcNow);

    // The answer of the receiver participant to a pacs.008, sent to the SPI
    public static byte[] Answer(Ispb receiverIspb, PaymentStatusEntry entry, DateTime utcNow) =>
        Create(receiverIspb, SpiMessageHeader.SpiIspb, entry, utcNow);

    private static byte[] Create(Ispb from, Ispb to, PaymentStatusEntry entry, DateTime utcNow)
    {
        string messageId = SpiMessageHeader.NewMessageId(from);
        bool hasReason = entry.Reason is not null || entry.AdditionalInformation is not null;

        return XmlDocumentBuilder.Create("Envelope", MessageDefinitions.Pacs002Namespace)
            .Element("AppHdr", header => SpiMessageHeader.Write(header, from, to, messageId, MessageDefinitions.Pacs002, utcNow))
            .Element("Document", document => document
                .Element("FIToFIPmtStsRpt", report => report
                    .Element("GrpHdr", groupHeader => groupHeader
                        .Element("MsgId", messageId)
                        .Element("CreDtTm", utcNow))
                    .Element("TxInfAndSts", transaction => transaction
                        .Element("OrgnlInstrId", entry.EndToEndId)
                        .Element("OrgnlEndToEndId", entry.EndToEndId)
                        .Element("TxSts", PaymentCodes.Code(entry.Status))
                        .OptionalElement("StsRsnInf", hasReason ? Reason(entry) : null)
                        .OptionalElement("FctvIntrBkSttlmDt", entry.SettledAtUtc is { } settledAtUtc
                            ? settlement => settlement.Element("DtTm", settledAtUtc)
                            : null)
                        .OptionalElement("OrgnlTxRef", entry.AccountingDate is { } accountingDate
                            ? reference => reference.Element("IntrBkSttlmDt", accountingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                            : null))))
            .ToBytes();
    }

    private static Action<XmlElementBuilder> Reason(PaymentStatusEntry entry) =>
        reason => reason
            .OptionalElement("Rsn", entry.Reason is { } code ? rsn => rsn.Element("Cd", PaymentCodes.Code(code)) : null)
            .OptionalElement("AddtlInf", Truncate(entry.AdditionalInformation));

    private static string? Truncate(string? value) =>
        value is { Length: > MaxAdditionalInformationLength } ? value[..MaxAdditionalInformationLength] : value;
}

internal sealed record PaymentStatusReportMessage(
    string MessageId,
    Ispb SenderIspb,
    IReadOnlyList<PaymentStatusEntry> Entries);

internal sealed record PaymentStatusEntry(
    string EndToEndId,
    TransactionStatus Status,
    PaymentRejectionReason? Reason = null,
    string? AdditionalInformation = null,
    DateTime? SettledAtUtc = null,
    DateOnly? AccountingDate = null);