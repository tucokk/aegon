using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Customers;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Customers;

public sealed class AddressTests
{
    private const string PostalCode = "01310100";
    private const string State = "SP";
    private const string City = "São Paulo";
    private const string Street = "Avenida Paulista, 1000";

    [Fact]
    public void Create_Should_ReturnAddress_WhenAllFieldsAreValid()
    {
        // Act
        Result<Address> result = Address.Create(PostalCode, State, City, Street);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.PostalCode.ShouldBe(PostalCode);
        result.Value.State.ShouldBe(State);
        result.Value.City.ShouldBe(City);
        result.Value.Street.ShouldBe(Street);
    }

    [Fact]
    public void Create_Should_TrimCityAndStreet()
    {
        // Act
        Result<Address> result = Address.Create(PostalCode, State, "  São Paulo  ", "  Avenida Paulista, 1000  ");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.City.ShouldBe(City);
        result.Value.Street.ShouldBe(Street);
    }

    [Fact]
    public void Create_Should_AcceptMaximumLengths()
    {
        // Act
        Result<Address> result = Address.Create(
            PostalCode,
            State,
            new string('a', Address.MaxCityLength),
            new string('b', Address.MaxStreetLength));

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("0131010")]
    [InlineData("013101000")]
    [InlineData("01310-10")]
    [InlineData("0131010A")]
    public void Create_Should_Fail_WhenPostalCodeIsInvalid(string postalCode)
    {
        // Act
        Result<Address> result = Address.Create(postalCode, State, City, Street);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.InvalidPostalCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("S")]
    [InlineData("SPP")]
    [InlineData("sp")]
    [InlineData("S1")]
    public void Create_Should_Fail_WhenStateIsInvalid(string state)
    {
        // Act
        Result<Address> result = Address.Create(PostalCode, state, City, Street);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.InvalidState);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenCityIsEmpty(string city)
    {
        // Act
        Result<Address> result = Address.Create(PostalCode, State, city, Street);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.CityRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenCityIsTooLong()
    {
        // Act
        Result<Address> result = Address.Create(
            PostalCode, State, new string('a', Address.MaxCityLength + 1), Street);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.CityTooLong(Address.MaxCityLength));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenStreetIsEmpty(string street)
    {
        // Act
        Result<Address> result = Address.Create(PostalCode, State, City, street);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.StreetRequired);
    }

    [Fact]
    public void Create_Should_Fail_WhenStreetIsTooLong()
    {
        // Act
        Result<Address> result = Address.Create(
            PostalCode, State, City, new string('b', Address.MaxStreetLength + 1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.StreetTooLong(Address.MaxStreetLength));
    }
}
