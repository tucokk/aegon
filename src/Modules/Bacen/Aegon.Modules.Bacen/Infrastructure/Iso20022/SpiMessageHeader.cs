using System.Security.Cryptography;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Xml;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

internal static class SpiMessageHeader
{
    public static readonly Ispb SpiIspb = Ispb.Create("00038166").Value;

    private const string Alphanumerics = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    public static string NewMessageId() => NewMessageId(SpiIspb);

    // MsgIdType: "M" + ISPB of the sender + 23 characters
    public static string NewMessageId(Ispb from) =>
        $"M{from.Value}{RandomNumberGenerator.GetString(Alphanumerics, 23)}";

    public static void Write(XmlElementBuilder header, Ispb to, string messageId, string definition, DateTime utcNow) =>
        Write(header, SpiIspb, to, messageId, definition, utcNow);

    public static void Write(XmlElementBuilder header, Ispb from, Ispb to, string messageId, string definition, DateTime utcNow) =>
        header
            .Element("Fr", party => Party(party, from))
            .Element("To", party => Party(party, to))
            .Element("BizMsgIdr", messageId)
            .Element("MsgDefIdr", definition)
            .Element("CreDt", utcNow)
            .Element("Sgntr");

    private static void Party(XmlElementBuilder party, Ispb ispb) =>
        party.Element("FIId", fi => 
            fi.Element("FinInstnId", id => 
                id.Element("Othr", other => 
                    other.Element("Id", ispb.Value))));
}
