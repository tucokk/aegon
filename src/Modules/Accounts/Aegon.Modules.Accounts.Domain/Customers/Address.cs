using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers;

public sealed record Address
{
    public const int PostalCodeLength = 8;
    public const int StateLength = 2;
    public const int MaxCityLength = 100;
    public const int MaxStreetLength = 200;

    public string PostalCode { get; }
    public string State { get; }
    public string City { get; }
    public string Street { get; }

    private Address(string postalCode, string state, string city, string street)
    {
        PostalCode = postalCode;
        State = state;
        City = city;
        Street = street;
    }

    public static Result<Address> Create(string postalCode, string state, string city, string street)
    {
        if (postalCode.Length != PostalCodeLength
            || !postalCode.All(char.IsAsciiDigit))
        {
            return AddressErrors.InvalidPostalCode;
        }

        if (state.Length != StateLength
            || !state.All(char.IsAsciiLetterUpper))
        {
            return AddressErrors.InvalidState;
        }

        string trimmedCity = city?.Trim() ?? string.Empty;
        if (trimmedCity.Length == 0)
        {
            return AddressErrors.CityRequired;
        }

        if (trimmedCity.Length > MaxCityLength)
        {
            return AddressErrors.CityTooLong(MaxCityLength);
        }

        string trimmedStreet = street?.Trim() ?? string.Empty;
        if (trimmedStreet.Length == 0)
        {
            return AddressErrors.StreetRequired;
        }

        if (trimmedStreet.Length > MaxStreetLength)
        {
            return AddressErrors.StreetTooLong(MaxStreetLength);
        }

        return new Address(postalCode, state, trimmedCity, trimmedStreet);
    }
}
