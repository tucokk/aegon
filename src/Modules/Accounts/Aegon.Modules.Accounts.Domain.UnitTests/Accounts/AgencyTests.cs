using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts;

public sealed class AgencyTests
{
    #region Default

    [Fact]
    public void Default_Should_BeAgency0001()
    {
        // Act & Assert
        Agency.Default.Value.ShouldBe("0001");
    }

    [Fact]
    public void Default_Should_BeEqualEveryTime()
    {
        // Act & Assert
        Agency.Default.ShouldBe(Agency.Default);
    }

    [Fact]
    public void Default_Should_BeAValidAgency()
    {
        // Act
        Result<Agency> result = Agency.Create(Agency.Default.Value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Agency.Default);
    }

    #endregion

    #region Create

    [Theory]
    [InlineData("0001")]
    [InlineData("0002")]
    [InlineData("1234")]
    [InlineData("9999")]
    public void Create_Should_ReturnAgency_WhenValueHasFourDigits(string value)
    {
        // Act
        Result<Agency> result = Agency.Create(value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("001")] // 3 digits
    [InlineData("00001")] // 5 digits
    [InlineData("00a1")] // letter
    [InlineData("0 01")] // space inside
    [InlineData(" 001")] // leading space
    [InlineData("0001 ")] // trailing space
    [InlineData("0-01")] // hyphen
    [InlineData("000.")] // punctuation
    [InlineData("٠٠٠١")] // non-ASCII digits
    public void Create_Should_ReturnInvalidFormatError_WhenValueIsInvalid(string? value)
    {
        // Act
        Result<Agency> result = Agency.Create(value);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Agencies.InvalidFormat");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnEqualAgencies_WhenValueIsTheSame()
    {
        // Act
        Agency first = Agency.Create("0002").Value;
        Agency second = Agency.Create("0002").Value;

        // Assert
        first.ShouldBe(second);
    }

    [Fact]
    public void Create_Should_ReturnDifferentAgencies_WhenValueIsDifferent()
    {
        // Act
        Agency first = Agency.Create("0001").Value;
        Agency second = Agency.Create("0002").Value;

        // Assert
        first.ShouldNotBe(second);
    }

    #endregion

    #region IsValid

    [Theory]
    [InlineData("0001")]
    [InlineData("9999")]
    public void IsValid_Should_ReturnTrue_WhenValueHasFourDigits(string value)
    {
        // Act & Assert
        Agency.IsValid(value).ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("001")]
    [InlineData("00001")]
    [InlineData("00a1")]
    [InlineData("٠٠٠١")] // non-ASCII digits
    public void IsValid_Should_ReturnFalse_WhenValueIsInvalid(string? value)
    {
        // Act & Assert
        Agency.IsValid(value).ShouldBeFalse();
    }

    #endregion
}
