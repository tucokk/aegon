using System.Xml.Linq;

namespace Aegon.Modules.Bacen.Xml;

public sealed class XmlElementBuilder : XmlNodeBuilder<XmlElementBuilder>
{
    internal XmlElementBuilder(XElement element)
        : base(element)
    {
    }
}
