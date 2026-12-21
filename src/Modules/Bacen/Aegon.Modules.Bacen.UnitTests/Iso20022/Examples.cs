using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

// Official examples of the SPI message package 5.13.2, copied from docs/bacen/sfn/mensageria/spi-5.13.2/exemplos
internal static class Examples
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Iso20022", "Examples");

    public static IEnumerable<string> All => Directory.GetFiles(Folder, "*.xml").Select(Path.GetFileName)!;

    public static byte[] Read(string name) => File.ReadAllBytes(Path.Combine(Folder, name));

    public static XDocument Load(string name) => XDocument.Load(Path.Combine(Folder, name));

    public static Ispb Sender(XDocument document)
    {
        XNamespace ns = document.Root!.Name.Namespace;

        return Ispb.Create(document.Root.Element(ns + "AppHdr")!.Element(ns + "Fr")!.Descendants(ns + "Id").Single().Value).Value;
    }

    public static byte[] ToBytes(XDocument document)
    {
        using var stream = new MemoryStream();
        document.Save(stream);

        return stream.ToArray();
    }
}
