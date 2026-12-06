using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using FluentValidation;
using DomainAddress = Aegon.Modules.Accounts.Domain.Customers.Address;

namespace Aegon.Modules.Accounts.Application.Customers.RegisterCustomer;

internal sealed class RegisterCustomerCommandValidator : AbstractValidator<RegisterCustomerCommand>
{
    public RegisterCustomerCommandValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .MaximumLength(CustomerConstants.MaxNameLength);

        RuleFor(command => command.Document)
            .NotEmpty()
            .Must(Document.IsValid)
            .WithMessage("'{PropertyName}' must be a valid CPF (11 digits) or CNPJ (14 characters).");

        RuleFor(command => command.TradingName)
            .MaximumLength(CustomerConstants.MaxTradingNameLength);

        When(command => !string.IsNullOrEmpty(command.Document) && Document.IsCnpj(command.Document), () =>
        {
            RuleFor(command => command.TradingName)
                .NotEmpty()
                .WithMessage("'{PropertyName}' is required when the document is a CNPJ.");
        });

        RuleFor(command => command.Address)
            .NotNull()
            .DependentRules(() =>
            {
                RuleFor(command => command.Address.PostalCode)
                    .NotEmpty()
                    .Matches($@"^\d{{{DomainAddress.PostalCodeLength}}}$")
                    .WithMessage("'{PropertyName}' must have 8 digits.");

                RuleFor(command => command.Address.State)
                    .NotEmpty()
                    .Matches("^[A-Z]{2}$")
                    .WithMessage("'{PropertyName}' must have 2 uppercase letters.");

                RuleFor(command => command.Address.City)
                    .NotEmpty()
                    .MaximumLength(DomainAddress.MaxCityLength);

                RuleFor(command => command.Address.Street)
                    .NotEmpty()
                    .MaximumLength(DomainAddress.MaxStreetLength);
            });
    }
}
