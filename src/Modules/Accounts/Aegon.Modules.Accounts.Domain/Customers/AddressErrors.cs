using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers;

public static class AddressErrors
{
    public static Error InvalidPostalCode => Error.Validation(
        "Addresses.InvalidPostalCode",
        $"The postal code must have exactly {Address.PostalCodeLength} digits.");

    public static Error InvalidState => Error.Validation(
        "Addresses.InvalidState",
        $"The state must have exactly {Address.StateLength} uppercase letters.");

    public static Error CityRequired => Error.Validation(
        "Addresses.CityRequired",
        "The city is required.");

    public static Error CityTooLong(int maxLength) => Error.Validation(
        "Addresses.CityTooLong",
        $"The city must have at most {maxLength} characters.");

    public static Error StreetRequired => Error.Validation(
        "Addresses.StreetRequired",
        "The street is required.");

    public static Error StreetTooLong(int maxLength) => Error.Validation(
        "Addresses.StreetTooLong",
        $"The street must have at most {maxLength} characters.");
}
