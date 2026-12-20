using System.Text;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Xml;

namespace Aegon.Modules.Bacen.UnitTests.Xml;

public sealed class XmlDocumentBuilderTests
{
    private const string Namespace = "https://www.bcb.gov.br/pi/pacs.008/1.16";

    [Fact]
    public void ToString_ShouldStartWithTheDeclaration()
    {
        // Act
        string xml = XmlDocumentBuilder.Create("Catalog").ToString();

        // Assert
        xml.ShouldBe("""<?xml version="1.0" encoding="UTF-8" standalone="no"?><Catalog />""");
    }

    [Fact]
    public void ToBytes_ShouldBeUtf8WithoutBom()
    {
        // Act
        byte[] bytes = XmlDocumentBuilder.Create("Catalog").ToBytes();

        // Assert
        bytes[0].ShouldBe((byte)'<');
        Encoding.UTF8.GetString(bytes).ShouldStartWith("<?xml");
    }

    [Fact]
    public void Element_ShouldInheritTheRootNamespace()
    {
        // Act
        XDocument document = XmlDocumentBuilder
            .Create("Envelope", Namespace)
            .Element("AppHdr", header => header.Element("BizMsgIdr", "M001"))
            .ToXDocument();

        // Assert
        XNamespace ns = Namespace;
        document.Root!.Element(ns + "AppHdr")!.Element(ns + "BizMsgIdr")!.Value.ShouldBe("M001");
        document.ToString().ShouldNotContain("xmlns=\"\"");
    }

    [Fact]
    public void Build_ShouldMatchTheBcbAppHdrExample()
    {
        // Arrange
        var createdAtUtc = new DateTime(2020, 1, 1, 8, 30, 12, DateTimeKind.Utc);

        // Act
        XDocument document = XmlDocumentBuilder
            .Create("Envelope", Namespace)
            .Element("AppHdr", header => header
                .Element("Fr", from => from.Element("FIId", id => id.Element("FinInstnId", institution => institution
                    .Element("Othr", other => other.Element("Id", "00038166")))))
                .Element("BizMsgIdr", "M0003816612345678901234567890123")
                .Element("MsgDefIdr", "pacs.008.spi.1.16")
                .Element("CreDt", createdAtUtc)
                .Element("Sgntr"))
            .ToXDocument();

        // Assert
        XDocument expected = XDocument.Parse(
            """
            <Envelope xmlns="https://www.bcb.gov.br/pi/pacs.008/1.16">
              <AppHdr>
                <Fr><FIId><FinInstnId><Othr><Id>00038166</Id></Othr></FinInstnId></FIId></Fr>
                <BizMsgIdr>M0003816612345678901234567890123</BizMsgIdr>
                <MsgDefIdr>pacs.008.spi.1.16</MsgDefIdr>
                <CreDt>2020-01-01T08:30:12.000Z</CreDt>
                <Sgntr/>
              </AppHdr>
            </Envelope>
            """);

        document.Root!.ToString().ShouldBe(expected.Root!.ToString());
    }

    [Fact]
    public void Element_ShouldFormatWithInvariantCultureAndKeepAttributes()
    {
        // Act
        string xml = XmlDocumentBuilder
            .Create("Tx")
            .Element("IntrBkSttlmAmt", amount => amount.Attribute("Ccy", "BRL").Value(1000m, "0.00"))
            .Element("NbOfTxs", 1)
            .ToString();

        // Assert
        xml.ShouldEndWith("""<Tx><IntrBkSttlmAmt Ccy="BRL">1000.00</IntrBkSttlmAmt><NbOfTxs>1</NbOfTxs></Tx>""");
    }

    [Fact]
    public void OptionalElement_ShouldSkipNullValues()
    {
        // Act
        string xml = XmlDocumentBuilder
            .Create("Tx")
            .OptionalElement("RmtInf", (string?)null)
            .OptionalElement("AccptncDtTm", (DateTime?)null)
            .OptionalElement("Purp", (Action<XmlElementBuilder>?)null)
            .OptionalElement("EndToEndId", "E001")
            .ToString();

        // Assert
        xml.ShouldEndWith("<Tx><EndToEndId>E001</EndToEndId></Tx>");
    }

    [Fact]
    public void Elements_ShouldRepeatTheElementForEachItem()
    {
        // Act
        string xml = XmlDocumentBuilder
            .Create("Catalog")
            .Elements("Message", ["pacs.008.spi.1.16", "pacs.002.spi.1.18"])
            .Elements("Tx", [1, 2], (tx, id) => tx.Element("Id", id))
            .ToString();

        // Assert
        xml.ShouldEndWith(
            "<Catalog><Message>pacs.008.spi.1.16</Message><Message>pacs.002.spi.1.18</Message>" +
            "<Tx><Id>1</Id></Tx><Tx><Id>2</Id></Tx></Catalog>");
    }

    [Fact]
    public void Value_ShouldConvertLocalDateTimeToUtc()
    {
        // Arrange
        var utc = new DateTime(2020, 1, 1, 8, 30, 12, 345, DateTimeKind.Utc);

        // Act
        string xml = XmlDocumentBuilder.Create("CreDt").Value(utc.ToLocalTime()).ToString();

        // Assert
        xml.ShouldEndWith("<CreDt>2020-01-01T08:30:12.345Z</CreDt>");
    }

    [Fact]
    public void Value_ShouldEscapeSpecialCharacters()
    {
        // Act
        string xml = XmlDocumentBuilder.Create("Ustrd").Value("A & B <C>").ToString();

        // Assert
        xml.ShouldEndWith("<Ustrd>A &amp; B &lt;C&gt;</Ustrd>");
    }
}
