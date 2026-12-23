using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

internal sealed record MessageSchema(string Definition, string Namespace, XmlSchemaSet Schemas);

// XSDs of the SPI message package 5.13.2, chosen by the Envelope namespace (docs/decisions/message-versions.md)
internal sealed class MessageSchemas
{
    private const string ResourcePrefix = "Schemas/";
    private const string ResourceSuffix = ".xsd";

    private readonly Dictionary<string, MessageSchema> _byNamespace = 
        Load().ToDictionary(s => s.Namespace);

    public MessageSchema? Find(XNamespace ns) => 
        _byNamespace.GetValueOrDefault(ns.NamespaceName);

    private static IEnumerable<MessageSchema> Load()
    {
        foreach (string name in AssemblyReference.Assembly.GetManifestResourceNames().Where(n => n.StartsWith(ResourcePrefix)))
        {
            using Stream stream = AssemblyReference.Assembly.GetManifestResourceStream(name)!;
            XmlSchema schema = XmlSchema.Read(stream, null)!;
            AllowEmptySignature(schema);

            var schemas = new XmlSchemaSet();
            schemas.Add(schema);
            schemas.Compile();

            yield return new MessageSchema(name[ResourcePrefix.Length..^ResourceSuffix.Length], schema.TargetNamespace!, schemas);
        }
    }

    // The official SignatureEnvelope requires an XMLDSig signature, which is out of the MILE-01 scope:
    // without this, even the BCB examples, all with an empty <Sgntr/>, fail
    private static void AllowEmptySignature(XmlSchema schema)
    {
        XmlSchemaComplexType envelope = schema.Items
            .OfType<XmlSchemaComplexType>()
            .Single(t => t.Name == "SignatureEnvelope");

        XmlSchemaAny signature = ((XmlSchemaSequence)envelope.Particle!).Items.OfType<XmlSchemaAny>().Single();
        signature.MinOccurs = 0;
        signature.ProcessContents = XmlSchemaContentProcessing.Lax;
    }
}
