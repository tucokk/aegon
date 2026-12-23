using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Features.Catalog;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

// Catálogo de Serviços do SFN, Volume VI, versão 5.13, p. 17: errors of the message layer
internal sealed class MessageValidator(MessageSchemas schemas, IOptions<CatalogOptions> catalog) : IMessageValidator
{
    // MsgIdType of the XSDs
    private static readonly Regex BusinessMessageIdPattern = 
        new("^M[0-9A-Z]{8}[a-zA-Z0-9]{23}$", RegexOptions.Compiled);

    private static readonly XmlReaderSettings ReaderSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null
    };

    public ValidatedMessage Validate(byte[] content, Ispb ispb)
    {
        XDocument document;
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(content), ReaderSettings);
            document = XDocument.Load(reader, LoadOptions.SetLineInfo);
        }
        catch (XmlException exception)
        {
            return new ValidatedMessage(null, null, MessageRejections.InvalidXml(
                Position(exception.LineNumber, exception.LinePosition),
                exception.Message));
        }

        XElement envelope = document.Root!;
        XNamespace ns = envelope.Name.Namespace;
        MessageSchema? schema = schemas.Find(ns);

        if (schema is null || !catalog.Value.In.Contains(schema.Definition))
        {
            return new ValidatedMessage(
                schema?.Definition, 
                null,
                MessageRejections.UnsupportedVersion(ns.NamespaceName));
        }

        string? businessMessageId = envelope.Element(ns + "AppHdr")?.Element(ns + "BizMsgIdr")?.Value;
        if (businessMessageId is null || !BusinessMessageIdPattern.IsMatch(businessMessageId))
        {
            businessMessageId = null;
        }

        MessageRejection? rejection = ValidateSchema(document, schema);
        if (rejection is not null)
        {
            return new ValidatedMessage(schema.Definition, businessMessageId, rejection);
        }

        string sender = envelope.Element(ns + "AppHdr")!.Element(ns + "Fr")!.Descendants(ns + "Id").Single().Value;
        if (sender != ispb.Value)
        {
            return new ValidatedMessage(schema.Definition, businessMessageId, MessageRejections.WrongSender(sender, ispb.Value));
        }

        return new ValidatedMessage(schema.Definition, businessMessageId, null);
    }

    public string? IdentifyDefinition(byte[] content)
    {
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(content), ReaderSettings);
            reader.MoveToContent();

            return schemas.Find(reader.NamespaceURI)?.Definition;
        }
        catch (XmlException)
        {
            return null;
        }
    }

    private static MessageRejection? ValidateSchema(XDocument document, MessageSchema schema)
    {
        var rejections = new List<MessageRejection>();
        
        document.Validate(schema.Schemas, (sender, e) => 
            rejections.Add(MessageRejections.InvalidXml(Location(sender, e), e.Message)));

        return rejections.FirstOrDefault();
    }

    private static string? Location(object? sender, ValidationEventArgs e) => sender switch
    {
        XElement element => element.Name.LocalName,
        XAttribute attribute => attribute.Name.LocalName,
        _ => Position(e.Exception.LineNumber, e.Exception.LinePosition)
    };

    private static string? Position(int line, int column) =>
        line > 0 ? $"Linha {line}, coluna {column}" : null;
}
