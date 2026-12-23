using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Xml;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

// admi.002.spi.1.5 (MessageReject), with the rules of ADMI002.xlsx and HEAD001.xlsx (mensageria 5.13.2)
internal static class MessageReject
{
    public const string Definition = MessageDefinitions.Admi002;
    public static readonly Ispb SpiIspb = SpiMessageHeader.SpiIspb;

    private const int MaxReasonLength = 35;
    private const int MaxTextLength = 350;
    private const int MaxAdditionalDataLength = 1000;

    // Ref: the MsgId when it can be read, otherwise "R" + PI-ResourceId
    public static byte[] Create(Ispb to, string reference, MessageRejection rejection, DateTime utcNow) =>
        XmlDocumentBuilder.Create("Envelope", MessageDefinitions.Admi002Namespace)
            .Element("AppHdr", header => SpiMessageHeader.Write(header, to, SpiMessageHeader.NewMessageId(), Definition, utcNow))
            .Element("Document", document => document
                .Element("admi.002.001.01", admi => admi
                    .Element("RltdRef", related => related.Element("Ref", reference))
                    .Element("Rsn", reason => reason
                        .Element("RjctgPtyRsn", Truncate(rejection.Reason, MaxReasonLength)!)
                        .Element("RjctnDtTm", utcNow)
                        .OptionalElement("ErrLctn", Truncate(rejection.Location, MaxTextLength))
                        .OptionalElement("RsnDesc", Truncate(rejection.Description, MaxTextLength))
                        .OptionalElement("AddtlData", Truncate(rejection.AdditionalData, MaxAdditionalDataLength)))))
            .ToBytes();

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
