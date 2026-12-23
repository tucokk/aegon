using System.Text;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Features.Catalog;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

public sealed class MessageValidatorTests
{
    private const string Pacs008 = "pacs.008_CONTA_1_msg.xml";

    private static readonly MessageSchemas Schemas = new();

    private static readonly string[] Catalog = ["pacs.008.spi.1.16", "pacs.002.spi.1.18", "admi.002.spi.1.5"];

    public static TheoryData<string> OfficialExamples => new(Examples.All);

    [Theory]
    [MemberData(nameof(OfficialExamples))]
    public void Validate_Should_AcceptTheOfficialExamples(string example)
    {
        // Arrange
        Ispb sender = Examples.Sender(Examples.Load(example));

        // Act
        ValidatedMessage result = Validator().Validate(Examples.Read(example), sender);

        // Assert
        result.Rejection.ShouldBeNull();
        result.Definition.ShouldNotBeNull();
    }

    [Fact]
    public void Validate_Should_RejectAsInvalidXml_WhenTheXmlIsMalformed()
    {
        // Act
        ValidatedMessage result = Validator().Validate("<Envelope><AppHdr></Envelope>"u8.ToArray(), Ispb.Create("00038166").Value);

        // Assert
        result.Rejection!.Reason.ShouldBe("XML inválido");
        result.Rejection.Location!.ShouldStartWith("Linha 1");
        result.Definition.ShouldBeNull();
        result.Reference.ShouldBeNull();
    }

    [Fact]
    public void Validate_Should_RejectAsInvalidXml_WhenTheXmlHasADtd()
    {
        // Arrange
        byte[] content = Encoding.UTF8.GetBytes("""<!DOCTYPE x [<!ENTITY e "e">]><Envelope>&e;</Envelope>""");

        // Act
        ValidatedMessage result = Validator().Validate(content, Ispb.Create("00038166").Value);

        // Assert
        result.Rejection!.Reason.ShouldBe("XML inválido");
    }

    [Fact]
    public void Validate_Should_RejectAsUnsupportedVersion_WhenTheNamespaceIsUnknown()
    {
        // Arrange
        XDocument document = Examples.Load(Pacs008);
        RenameNamespace(document, "https://www.bcb.gov.br/pi/pacs.008/1.15");

        // Act
        ValidatedMessage result = Validator().Validate(Examples.ToBytes(document), Examples.Sender(document));

        // Assert
        result.Rejection!.Reason.ShouldBe("Versão de mensagem não aceita");
        result.Definition.ShouldBeNull();
        result.Reference.ShouldBeNull();
    }

    [Fact]
    public void Validate_Should_RejectAsUnsupportedVersion_WhenTheVersionIsNotInTheCatalog()
    {
        // Arrange
        XDocument document = Examples.Load(Pacs008);

        // Act
        ValidatedMessage result = Validator(["pacs.002.spi.1.18"]).Validate(Examples.ToBytes(document), Examples.Sender(document));

        // Assert
        result.Rejection!.Reason.ShouldBe("Versão de mensagem não aceita");
        result.Definition.ShouldBe("pacs.008.spi.1.16");
    }

    [Fact]
    public void Validate_Should_RejectAsInvalidXml_WithTheElementAndTheMsgId_WhenTheXsdFails()
    {
        // Arrange
        XDocument document = Examples.Load(Pacs008);
        XNamespace ns = document.Root!.Name.Namespace;
        document.Descendants(ns + "NbOfTxs").Single().Value = "one";

        // Act
        ValidatedMessage result = Validator().Validate(Examples.ToBytes(document), Examples.Sender(document));

        // Assert
        result.Rejection!.Reason.ShouldBe("XML inválido");
        result.Rejection.Location.ShouldBe("NbOfTxs");
        result.Rejection.Description.ShouldNotBeNullOrWhiteSpace();
        result.Reference.ShouldBe("M0003816612345678901234567890123");
    }

    [Fact]
    public void Validate_Should_LeaveTheMsgIdOut_WhenItIsNotInTheExpectedFormat()
    {
        // Arrange
        XDocument document = Examples.Load(Pacs008);
        XNamespace ns = document.Root!.Name.Namespace;
        document.Descendants(ns + "BizMsgIdr").Single().Value = "not-a-msg-id";

        // Act
        ValidatedMessage result = Validator().Validate(Examples.ToBytes(document), Examples.Sender(document));

        // Assert
        result.Rejection!.Location.ShouldBe("BizMsgIdr");
        result.Reference.ShouldBeNull();
    }

    [Fact]
    public void Validate_Should_RejectAsWrongSender_WhenFrDiffersFromTheIspbOfTheRequest()
    {
        // Act
        ValidatedMessage result = Validator().Validate(Examples.Read(Pacs008), Ispb.Create("99999010").Value);

        // Assert
        result.Rejection!.Reason.ShouldBe("Remetente incorreto");
        result.Rejection.Location.ShouldBe("Fr");
        result.Reference.ShouldBe("M0003816612345678901234567890123");
    }

    [Fact]
    public void IdentifyDefinition_Should_ReturnTheDefinitionOfTheNamespace()
    {
        // Act
        string? definition = Validator().IdentifyDefinition(Examples.Read(Pacs008));

        // Assert
        definition.ShouldBe("pacs.008.spi.1.16");
    }

    [Theory]
    [InlineData("<Envelope xmlns=\"urn:unknown\"/>")]
    [InlineData("<Envelope><AppHdr></Envelope>")]
    [InlineData("not xml")]
    public void IdentifyDefinition_Should_ReturnNull_WhenTheMessageIsNotInTheCatalog(string content)
    {
        // Act
        string? definition = Validator().IdentifyDefinition(Encoding.UTF8.GetBytes(content));

        // Assert
        definition.ShouldBeNull();
    }

    private static MessageValidator Validator(string[]? catalog = null) =>
        new(Schemas, Options.Create(new CatalogOptions { In = catalog ?? Catalog }));

    private static void RenameNamespace(XDocument document, XNamespace ns)
    {
        foreach (XElement element in document.Descendants())
        {
            element.Name = ns + element.Name.LocalName;
        }

        document.Root!.Attribute("xmlns")!.Value = ns.NamespaceName;
    }
}
