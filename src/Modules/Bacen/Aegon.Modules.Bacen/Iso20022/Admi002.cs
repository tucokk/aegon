using System.Security.Cryptography;
using Aegon.Modules.Bacen.Xml;

namespace Aegon.Modules.Bacen.Iso20022;

// admi.002.spi.1.5, with the rules of ADMI002.xlsx and HEAD001.xlsx (mensageria 5.13.2)
internal static class Admi002
{
    public const string Definition = "admi.002.spi.1.5";
    public const string SpiIspb = "00038166";

    private const string Namespace = "https://www.bcb.gov.br/pi/admi.002/1.5";
    private const string Alphanumerics = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    private const int MaxReasonLength = 35;
    private const int MaxTextLength = 350;

    // Ref: the MsgId when it can be read, otherwise "R" + PI-ResourceId
    public static byte[] Create(string to, string reference, MessageRejection rejection, DateTime utcNow) =>
        XmlDocumentBuilder.Create("Envelope", Namespace)
            .Element("AppHdr", header => header
                .Element("Fr", party => Party(party, SpiIspb))
                .Element("To", party => Party(party, to))
                .Element("BizMsgIdr", NewBusinessMessageId())
                .Element("MsgDefIdr", Definition)
                .Element("CreDt", utcNow)
                .Element("Sgntr"))
            .Element("Document", document => document
                .Element("admi.002.001.01", admi => admi
                    .Element("RltdRef", related => related.Element("Ref", reference))
                    .Element("Rsn", reason => reason
                        .Element("RjctgPtyRsn", Truncate(rejection.Reason, MaxReasonLength)!)
                        .Element("RjctnDtTm", utcNow)
                        .OptionalElement("ErrLctn", Truncate(rejection.Location, MaxTextLength))
                        .OptionalElement("RsnDesc", Truncate(rejection.Description, MaxTextLength)))))
            .ToBytes();

    private static void Party(XmlElementBuilder party, string ispb) =>
        party.Element("FIId", fi => 
            fi.Element("FinInstnId", id => 
                id.Element("Othr", other => 
                    other.Element("Id", ispb))));

    private static string NewBusinessMessageId() =>
        $"M{SpiIspb}{RandomNumberGenerator.GetString(Alphanumerics, 23)}";

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
