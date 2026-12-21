using System.Globalization;
using System.Xml.Linq;

namespace Aegon.Modules.Bacen.Xml;

public abstract class XmlNodeBuilder<TSelf>
    where TSelf : XmlNodeBuilder<TSelf>
{
    private const string UtcDateTimeFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";

    private protected XmlNodeBuilder(XElement element)
    {
        Node = element;
    }

    private protected XElement Node { get; }

    private TSelf Self => (TSelf)this;

    public TSelf Attribute(string name, string value)
    {
        Node.SetAttributeValue(name, value);

        return Self;
    }

    public TSelf Value(string value)
    {
        Node.Value = value;

        return Self;
    }

    public TSelf Value<T>(T value, string? format = null)
        where T : IFormattable =>
        Value(value.ToString(format, CultureInfo.InvariantCulture));

    public TSelf Value(DateTime value) =>
        Value(ToUtc(value).ToString(UtcDateTimeFormat, CultureInfo.InvariantCulture));

    public TSelf Element(string name) => AddChild(name, _ => { });

    public TSelf Element(string name, string value) => AddChild(name, child => child.Value(value));

    public TSelf Element<T>(string name, T value, string? format = null)
        where T : IFormattable =>
        AddChild(name, child => child.Value(value, format));

    public TSelf Element(string name, DateTime value) => AddChild(name, child => child.Value(value));

    public TSelf Element(string name, Action<XmlElementBuilder> configure) => AddChild(name, configure);

    // Adds an element built elsewhere, such as a part copied from a received message
    public TSelf Element(XElement element)
    {
        Node.Add(new XElement(element));

        return Self;
    }

    public TSelf OptionalElement(string name, string? value) =>
        value is null ? Self : Element(name, value);

    public TSelf OptionalElement(string name, DateTime? value) =>
        value is null ? Self : Element(name, value.Value);

    public TSelf OptionalElement(string name, Action<XmlElementBuilder>? configure) =>
        configure is null ? Self : Element(name, configure);

    public TSelf Elements(string name, IEnumerable<string> values)
    {
        foreach (string value in values)
        {
            Element(name, value);
        }

        return Self;
    }

    public TSelf Elements<TItem>(string name, IEnumerable<TItem> items, Action<XmlElementBuilder, TItem> configure)
    {
        foreach (TItem item in items)
        {
            Element(name, child => configure(child, item));
        }

        return Self;
    }

    private TSelf AddChild(string name, Action<XmlElementBuilder> configure)
    {
        var child = new XElement(Node.Name.Namespace + name);
        configure(new XmlElementBuilder(child));
        Node.Add(child);

        return Self;
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value
    };
}
