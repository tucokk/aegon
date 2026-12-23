using System.Globalization;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;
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
                OriginalInstruction.From(transaction.ToString(SaveOptions.DisableFormatting)),
                ReceiverAccount(transaction),
                DateTime.Parse(
                    transaction.Element(Ns + "AccptncDtTm")!.Value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal)))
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

    // A payment order of a participant to the SPI, with the minimum of a Pix by manual entry (MANU)
    public static byte[] Initiate(Ispb payerIspb, OutgoingTransfer transfer, DateTime utcNow)
    {
        string messageId = SpiMessageHeader.NewMessageId(payerIspb);

        return XmlDocumentBuilder.Create("Envelope", MessageDefinitions.Pacs008Namespace)
            .Element("AppHdr", header => SpiMessageHeader.Write(header, payerIspb, SpiMessageHeader.SpiIspb, messageId, MessageDefinitions.Pacs008, utcNow))
            .Element("Document", document => document
                .Element("FIToFICstmrCdtTrf", order => order
                    .Element("GrpHdr", groupHeader => groupHeader
                        .Element("MsgId", messageId)
                        .Element("CreDtTm", utcNow)
                        .Element("NbOfTxs", "1")
                        .Element("SttlmInf", settlement => settlement.Element("SttlmMtd", "CLRG"))
                        .Element("PmtTpInf", paymentType => paymentType
                            .Element("InstrPrty", PaymentCodes.Code(PaymentPriority.High))
                            .Element("SvcLvl", serviceLevel => serviceLevel.Element("Prtry", PaymentCodes.Code(PaymentServiceLevel.Instant)))))
                    .Element("CdtTrfTxInf", transaction => transaction
                        .Element("PmtId", id => id.Element("EndToEndId", transfer.EndToEndIdentifier.Value))
                        .Element("IntrBkSttlmAmt", amount => amount
                            .Attribute("Ccy", "BRL")
                            .Value(transfer.Amount, "0.00"))
                        .Element("AccptncDtTm", utcNow)
                        .Element("ChrgBr", "SLEV")
                        .Element("MndtRltdInf", mandate => mandate
                            .Element("Tp", type => type.Element("LclInstrm", instrument => instrument.Element("Prtry", "MANU"))))
                        .Element("Dbtr", debtor => debtor
                            .Element("Nm", transfer.Payer.Name!)
                            .Element("Id", person => Document(person, transfer.Payer.Document)))
                        .Element("DbtrAcct", account => Account(account, transfer.Payer))
                        .Element("DbtrAgt", agent => Member(agent, payerIspb))
                        .Element("CdtrAgt", agent => Member(agent, transfer.ReceiverIspb))
                        .Element("Cdtr", creditor => creditor.Element("Id", person => Document(person, transfer.Receiver.Document)))
                        .Element("CdtrAcct", account => Account(account, transfer.Receiver))
                        .Element("Purp", purpose => purpose.Element("Cd", "IPAY"))
                        .OptionalElement("RmtInf", transfer.Description is { } description
                            ? remittance => remittance.Element("Ustrd", description)
                            : null))))
            .ToBytes();
    }

    private static void Document(XmlElementBuilder person, string document) =>
        person.Element("PrvtId", id => id.Element("Othr", other => other.Element("Id", document)));

    private static void Account(XmlElementBuilder account, UserAccount owner) =>
        account
            .Element("Id", id => id.Element("Othr", other => other
                .Element("Id", owner.Number)
                .OptionalElement("Issr", owner.Agency)))
            .Element("Tp", type => type.Element("Cd", PaymentCodes.Code(owner.Type)));

    private static void Member(XmlElementBuilder agent, Ispb ispb) =>
        agent.Element("FinInstnId", institution => institution
            .Element("ClrSysMmbId", member => member.Element("MmbId", ispb.Value)));

    private static CreditTransferAccount ReceiverAccount(XElement transaction)
    {
        XElement account = transaction.Element(Ns + "CdtrAcct")!.Element(Ns + "Id")!.Element(Ns + "Othr")!;

        return new CreditTransferAccount(account.Element(Ns + "Id")!.Value, account.Element(Ns + "Issr")?.Value);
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
    OriginalInstruction OriginalInstruction,
    CreditTransferAccount ReceiverAccount,
    DateTime AcceptedAtUtc);

internal sealed record CreditTransferAccount(string Number, string? Agency);