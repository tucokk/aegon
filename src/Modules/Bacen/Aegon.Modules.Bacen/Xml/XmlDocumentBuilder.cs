using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Aegon.Modules.Bacen.Xml;

public sealed class XmlDocumentBuilder : XmlNodeBuilder<XmlDocumentBuilder>
{
    // Same declaration as the BCB message examples
    private const string Declaration = """<?xml version="1.0" encoding="UTF-8" standalone="no"?>""";

    private static readonly XmlWriterSettings WriterSettings = new()
    {
        OmitXmlDeclaration = true,
        Indent = false
    };

    private XmlDocumentBuilder(XElement root)
        : base(root)
    {
    }

    public static XmlDocumentBuilder Create(string rootName, string? namespaceUri = null)
    {
        XNamespace ns = namespaceUri ?? XNamespace.None;

        return new XmlDocumentBuilder(new XElement(ns + rootName));
    }

    public XDocument ToXDocument() => new(new XElement(Node));

    public override string ToString()
    {
        var builder = new StringBuilder(Declaration);

        using (var writer = XmlWriter.Create(builder, WriterSettings))
        {
            Node.Save(writer);
        }

        return builder.ToString();
    }

    public byte[] ToBytes() => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(ToString());
}
