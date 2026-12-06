using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Common;

public sealed class ReconciliationIdentifierTests
{
    #region Create

    [Theory]
    [InlineData("A")]
    [InlineData("payment-8f3a")]
    [InlineData("Identificador com acentuação: ção ✓")]
    [InlineData("a b c")]
    public void Create_Should_ReturnSuccess_WhenValueIsValid(string value)
    {
        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create(value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(value);
    }

    [Theory]
    [InlineData("  abc  ", "abc")]
    [InlineData("abc ", "abc")]
    [InlineData(" abc", "abc")]
    [InlineData("\tabc\n", "abc")]
    public void Create_Should_TrimValue_WhenValueHasSurroundingWhitespace(string value, string expected)
    {
        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create(value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(expected);
    }

    [Fact]
    public void Create_Should_KeepInnerWhitespace_WhenValueHasSpacesInTheMiddle()
    {
        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create("  a   b  ");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("a   b");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Create_Should_ReturnRequired_WhenValueIsNullEmptyOrWhitespace(string? value)
    {
        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create(value);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReconciliationIdentifierErrors.Required);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenValueHasMaxLength()
    {
        // Arrange
        string value = new('x', ReconciliationIdentifier.MaxLength);

        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create(value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(value);
    }

    [Fact]
    public void Create_Should_ReturnTooLong_WhenValueExceedsMaxLength()
    {
        // Arrange
        string value = new('x', ReconciliationIdentifier.MaxLength + 1);

        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create(value);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReconciliationIdentifierErrors.TooLong(ReconciliationIdentifier.MaxLength));
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenValueHasMaxLengthAfterTrim()
    {
        // Arrange
        string value = $"  {new string('x', ReconciliationIdentifier.MaxLength)}  ";

        // Act
        Result<ReconciliationIdentifier> result = ReconciliationIdentifier.Create(value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.Length.ShouldBe(ReconciliationIdentifier.MaxLength);
    }

    #endregion

    #region Equality

    [Fact]
    public void Equals_Should_BeTrue_WhenValuesAreEqualAfterTrim()
    {
        // Arrange
        ReconciliationIdentifier first = ReconciliationIdentifier.Create(" abc ").Value;
        ReconciliationIdentifier second = ReconciliationIdentifier.Create("abc").Value;

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void Equals_Should_BeFalse_WhenValuesDifferByCase()
    {
        // Arrange
        ReconciliationIdentifier lower = ReconciliationIdentifier.Create("abc").Value;
        ReconciliationIdentifier upper = ReconciliationIdentifier.Create("ABC").Value;

        // Assert
        lower.ShouldNotBe(upper);
    }

    [Fact]
    public void ToString_Should_ReturnValue()
    {
        // Act
        ReconciliationIdentifier identifier = ReconciliationIdentifier.Create("abc").Value;

        // Assert
        identifier.ToString().ShouldBe("abc");
    }

    #endregion
}
