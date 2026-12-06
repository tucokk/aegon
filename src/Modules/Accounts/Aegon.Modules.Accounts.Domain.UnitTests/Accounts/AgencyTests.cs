using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts;

public sealed class AgencyTests
{
    [Fact]
    public void Create_Should_ReturnAgency_WhenValueHasFourDigits()
    {
        // Act
        Result<Agency> result = Agency.Create("0001");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("0001");
    }

    [Theory]
    [InlineData("")]
    [InlineData("001")]
    [InlineData("00001")]
    [InlineData("ABCD")]
    [InlineData("00 1")]
    [InlineData("000١")] // non-ASCII digit
    public void Create_Should_ReturnInvalid_WhenValueIsNotFourAsciiDigits(string value)
    {
        // Act
        Result<Agency> result = Agency.Create(value);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AgencyErrors.Invalid);
    }

    [Fact]
    public void Default_Should_BeValid()
    {
        // Act
        Result<Agency> result = Agency.Create(Agency.Default.Value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(Agency.Default);
    }
}
