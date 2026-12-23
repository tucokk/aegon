using System.Globalization;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace Aegon.Modules.Bacen.IntegrationTests.Payments;

// Messages a participant sends to the SPI, built from the official examples of the 5.13.2 package
internal static class PaymentMessages
{
    private const string Alphanumerics = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    public static string NewEndToEndId(string payer, DateTime? createdAtUtc = null) =>
        $"E{payer}{(createdAtUtc ?? DateTime.UtcNow).ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture)}{Random(11)}";

    public static string CreditTransfer(
        string sender,
        string endToEndId,
        string payer,
        string receiver,
        decimal amount,
        int? declaredTransactions = null,
        string? receiverAccount = null,
        DateTime? acceptedAtUtc = null)
    {
        XDocument document = Load("pacs.008_CONTA_1_msg.xml");
        XNamespace ns = document.Root!.Name.Namespace;

        Header(document, sender);
        document.Descendants(ns + "NbOfTxs").Single().Value = (declaredTransactions ?? 1).ToString(CultureInfo.InvariantCulture);
        document.Descendants(ns + "EndToEndId").Single().Value = endToEndId;
        document.Descendants(ns + "IntrBkSttlmAmt").Single().Value = amount.ToString("0.00", CultureInfo.InvariantCulture);
        document.Descendants(ns + "DbtrAgt").Descendants(ns + "MmbId").Single().Value = payer;
        document.Descendants(ns + "CdtrAgt").Descendants(ns + "MmbId").Single().Value = receiver;
        document.Descendants(ns + "AccptncDtTm").Single().Value = (acceptedAtUtc ?? DateTime.UtcNow)
            .ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);

        if (receiverAccount is not null)
        {
            XElement account = document.Descendants(ns + "CdtrAcct").Single().Element(ns + "Id")!.Element(ns + "Othr")!;
            account.Element(ns + "Id")!.Value = receiverAccount;
        }

        return document.ToString();
    }

    public static string StatusReport(string sender, string endToEndId, string status, string? reason = null)
    {
        XDocument document = Load("pacs.002_PSP_1_msg.xml");
        XNamespace ns = document.Root!.Name.Namespace;

        Header(document, sender);
        document.Descendants(ns + "OrgnlInstrId").Single().Value = endToEndId;
        document.Descendants(ns + "OrgnlEndToEndId").Single().Value = endToEndId;

        XElement transactionStatus = document.Descendants(ns + "TxSts").Single();
        transactionStatus.Value = status;

        if (reason is not null)
        {
            transactionStatus.AddAfterSelf(new XElement(ns + "StsRsnInf",
                new XElement(ns + "Rsn", new XElement(ns + "Cd", reason)),
                new XElement(ns + "AddtlInf", "Conta do recebedor encerrada")));
        }

        return document.ToString();
    }

    private static void Header(XDocument document, string sender)
    {
        XNamespace ns = document.Root!.Name.Namespace;
        string messageId = $"M{sender}{Random(23)}";

        document.Root.Element(ns + "AppHdr")!.Element(ns + "Fr")!.Descendants(ns + "Id").Single().Value = sender;
        document.Descendants(ns + "BizMsgIdr").Single().Value = messageId;
        document.Descendants(ns + "MsgId").Single().Value = messageId;
    }

    private static XDocument Load(string name) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Messages", "Examples", name));

    private static string Random(int length) => RandomNumberGenerator.GetString(Alphanumerics, length);
}
