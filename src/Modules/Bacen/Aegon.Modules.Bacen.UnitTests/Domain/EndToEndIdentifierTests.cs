using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class EndToEndIdentifierTests
{
    [Fact]
    public void Create_Should_ReadTheCreationInstant()
    {
        // Act
        var valid = EndToEndIdentifier.Create("E999990102026122014309abcDEF1234");

        // Assert
        valid.IsSuccess.ShouldBeTrue();
        valid.Value.Value.ShouldBe("E999990102026122014309abcDEF1234");
        valid.Value.CreatedAtUtc.ShouldBe(new DateTime(2026, 12, 20, 14, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void New_Should_IdentifyThePayerAndTheCreationMinute()
    {
        // Arrange
        DateTime utcNow = new(2026, 12, 22, 9, 15, 42, DateTimeKind.Utc);
        Ispb payer = Ispb.Create("99999020").Value;

        // Act
        var identifier = EndToEndIdentifier.New(payer, utcNow);

        // Assert
        identifier.Value.ShouldStartWith("E99999020202612220915");
        identifier.Value.Length.ShouldBe(EndToEndIdentifier.Length);
        identifier.CreatedAtUtc.ShouldBe(new DateTime(2026, 12, 22, 9, 15, 0, DateTimeKind.Utc));
        EndToEndIdentifier.New(payer, utcNow).ShouldNotBe(identifier);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("D999990102026122014309abcDEF1234")]
    [InlineData("e999990102026122014309abcDEF1234")]
    [InlineData("E999990102026122014309abcDEF123")]
    [InlineData("E999990102026132014309abcDEF1234")]
    [InlineData("E999990102026023114309abcDEF1234")]
    public void Create_Should_Fail_WhenTheFormatIsInvalid(string? value)
    {
        // Act
        var result = EndToEndIdentifier.Create(value);

        // Assert
        result.Error.ShouldBe(EndToEndIdentifierErrors.InvalidFormat);
    }

    [Fact]
    public void Create_Should_CompareByValue()
    {
        // Act
        var first = EndToEndIdentifier.Create("E999990102026122014309abcDEF1234").Value;
        var second = EndToEndIdentifier.Create("E999990102026122014309abcDEF1234").Value;

        // Assert
        first.ShouldBe(second);
    }
}
