using Aegon.Modules.Accounts.Domain.Accounts;
using FluentValidation;

namespace Aegon.Modules.Accounts.Application.Accounts.FindAccount;

internal sealed class FindAccountQueryValidator : AbstractValidator<FindAccountQuery>
{
    public FindAccountQueryValidator()
    {
        RuleFor(query => query.Agency)
            .NotEmpty()
            .Must(agency => Domain.Accounts.Agency.Create(agency).IsSuccess)
            .WithMessage($"'{{PropertyName}}' must have {Domain.Accounts.Agency.Length} digits.");

        RuleFor(query => query.AccountNumber)
            .NotEmpty()
            .DependentRules(() =>
            {
                // Format and check digit are conferred by the domain, once the sequence is informed.
                RuleFor(query => query.Digit)
                    .Must((query, digit) => Domain.Accounts.AccountNumber.Parse(query.AccountNumber, digit).IsSuccess)
                    .WithMessage("'{PropertyName}' does not match the account number.");
            });
    }
}
