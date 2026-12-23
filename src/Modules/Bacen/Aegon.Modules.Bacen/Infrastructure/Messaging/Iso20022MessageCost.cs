using System.Xml;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;

namespace Aegon.Modules.Bacen.Infrastructure.Messaging;

// Counted before the validation: content that is not a message of the catalog costs 1
internal sealed class Iso20022MessageCost : IMessageCost
{
    private const decimal PerMessage = 1m;
    private const decimal PerCreditTransfer = 1m;
    private const decimal PerStatusReport = 0.2m;

    private static readonly XmlReaderSettings ReaderSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null
    };

    public decimal Of(byte[] content)
    {
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(content), ReaderSettings);
            XDocument document = XDocument.Load(reader);

            return document.Root?.Name.NamespaceName switch
            {
                MessageDefinitions.Pacs008Namespace => Operations(document, "CdtTrfTxInf") * PerCreditTransfer,
                MessageDefinitions.Pacs002Namespace => Operations(document, "TxInfAndSts") * PerStatusReport,
                _ => PerMessage
            };
        }
        catch (XmlException)
        {
            return PerMessage;
        }
    }

    private static int Operations(XDocument document, string localName) =>
        Math.Max(document.Descendants().Count(e => e.Name.LocalName == localName), 1);
}
