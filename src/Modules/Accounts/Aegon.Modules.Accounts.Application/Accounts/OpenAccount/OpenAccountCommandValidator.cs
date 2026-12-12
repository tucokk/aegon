using Aegon.Modules.Accounts.Application.Abstractions.Validation;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using FluentValidation;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

internal sealed class OpenAccountCommandValidator : AbstractValidator<OpenAccountCommand>
{
    public OpenAccountCommandValidator()
    {
        RuleFor(command => command.Document)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(DocumentErrors.InvalidFormat)
            .Must(Document.IsValid).WithError(DocumentErrors.InvalidFormat);

        RuleFor(command => command.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(CustomerErrors.NameRequired)
            .MaximumLength(Customer.MaxNameLength).WithError(CustomerErrors.NameTooLong(Customer.MaxNameLength));

        // Only individuals (CPF) can open an account for now, and they have no trade name.
        // The legal-entity story (CNPJ) relaxes this rule.
        RuleFor(command => command.TradeName)
            .Empty().WithError(CustomerErrors.TradeNameNotAllowed);
    }
}
