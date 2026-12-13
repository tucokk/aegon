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

        // Only legal entities (CNPJ) have a trade name. A blank value means "no trade name".
        RuleFor(command => command.TradeName)
            .Empty().WithError(CustomerErrors.TradeNameNotAllowed)
            .When(command => IsCpf(command.Document));

        RuleFor(command => command.TradeName)
            .Must(tradeName => tradeName!.Trim().Length <= Customer.MaxTradeNameLength)
            .WithError(CustomerErrors.TradeNameTooLong(Customer.MaxTradeNameLength))
            .When(command => !string.IsNullOrWhiteSpace(command.TradeName));
    }

    private static bool IsCpf(string document) =>
        !string.IsNullOrWhiteSpace(document)
        && Document.Create(document).TryGetValue(out Document parsed, out _)
        && parsed.Type.IsCpf;
}
