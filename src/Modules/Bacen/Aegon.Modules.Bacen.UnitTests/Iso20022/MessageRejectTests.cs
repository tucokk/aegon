using System.Xml.Linq;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Features.Catalog;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.UnitTests.Iso20022;

public sealed class MessageRejectTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 20, 10, 30, 12, 345, DateTimeKind.Utc);

    private static readonly XNamespace Ns = "https://www.bcb.gov.br/pi/admi.002/1.5";

    [Fact]
    public void Create_Should_BeValidAgainstTheXsd()
    {
        // Act
        byte[] content = MessageReject.Create(Ispb.Create("99999010").Value, "RUEkBcEPZ/0RXw6MnruFHGaLlc9V3j7IN", MessageRejections.InvalidXml("NbOfTxs", "Invalid value"), UtcNow);

        // Assert
        var validator = new MessageValidator(
            new MessageSchemas(),
            Options.Create(new CatalogOptions { In = [MessageReject.Definition] }));

        validator.Validate(content, MessageReject.SpiIspb).Rejection.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_AddressTheSenderFromTheSpi()
    {
        // Act
        XDocument admi002 = Load(MessageReject.Create(Ispb.Create("99999010").Value, "M9999901012345678901234567890123", MessageRejections.WrongSender("99999020", "99999010"), UtcNow));

        // Assert
        XElement header = admi002.Root!.Element(Ns + "AppHdr")!;
        header.Element(Ns + "Fr")!.Descendants(Ns + "Id").Single().Value.ShouldBe("00038166");
        header.Element(Ns + "To")!.Descendants(Ns + "Id").Single().Value.ShouldBe("99999010");
        header.Element(Ns + "BizMsgIdr")!.Value.ShouldMatch("^M00038166[a-zA-Z0-9]{23}$");
        header.Element(Ns + "MsgDefIdr")!.Value.ShouldBe("admi.002.spi.1.5");
        header.Element(Ns + "CreDt")!.Value.ShouldBe("2026-12-20T10:30:12.345Z");
    }

    [Fact]
    public void Create_Should_FillTheReferenceAndTheReason()
    {
        // Act
        XDocument admi002 = Load(MessageReject.Create(Ispb.Create("99999010").Value, "M9999901012345678901234567890123", MessageRejections.WrongSender("99999020", "99999010"), UtcNow));

        // Assert
        admi002.Descendants(Ns + "Ref").Single().Value.ShouldBe("M9999901012345678901234567890123");
        admi002.Descendants(Ns + "RjctgPtyRsn").Single().Value.ShouldBe("Remetente incorreto");
        admi002.Descendants(Ns + "RjctnDtTm").Single().Value.ShouldBe("2026-12-20T10:30:12.345Z");
        admi002.Descendants(Ns + "ErrLctn").Single().Value.ShouldBe("Fr");
        admi002.Descendants(Ns + "RsnDesc").Single().Value.ShouldContain("99999020");
    }

    [Fact]
    public void Create_Should_TruncateTheDescriptionAndLeaveTheMissingLocationOut()
    {
        // Arrange
        var rejection = new MessageRejection("XML inválido", null, new string('x', 400));

        // Act
        XDocument admi002 = Load(MessageReject.Create(Ispb.Create("99999010").Value, "R1", rejection, UtcNow));

        // Assert
        admi002.Descendants(Ns + "RsnDesc").Single().Value.Length.ShouldBe(350);
        admi002.Descendants(Ns + "ErrLctn").ShouldBeEmpty();
    }

    [Fact]
    public void Create_Should_PointToTheOperation_WhenTheSpiFailsToProcessIt()
    {
        // Act
        byte[] content = MessageReject.Create(
            Ispb.Create("99999020").Value,
            "M9999902012345678901234567890123",
            MessageRejections.ProcessingError("E999990102026122014309abcDEF1234", "Sem pagamento"),
            UtcNow);

        // Assert
        XDocument admi002 = Load(content);
        admi002.Descendants(Ns + "RjctgPtyRsn").Single().Value.ShouldBe("Erro no processamento do SPI");
        admi002.Descendants(Ns + "AddtlData").Single().Value.ShouldBe("EndToEndId=E999990102026122014309abcDEF1234");

        var validator = new MessageValidator(
            new MessageSchemas(),
            Options.Create(new CatalogOptions { In = [MessageReject.Definition] }));

        validator.Validate(content, MessageReject.SpiIspb).Rejection.ShouldBeNull();
    }

    private static XDocument Load(byte[] content) => XDocument.Load(new MemoryStream(content));
}
