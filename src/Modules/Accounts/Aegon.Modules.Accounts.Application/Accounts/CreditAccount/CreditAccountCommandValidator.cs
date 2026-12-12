using Aegon.Modules.Accounts.Application.Abstractions.Validation;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Movements;
using FluentValidation;

namespace Aegon.Modules.Accounts.Application.Accounts.CreditAccount;

internal sealed class CreditAccountCommandValidator : AbstractValidator<CreditAccountCommand>
{
    public CreditAccountCommandValidator()
    {
        RuleFor(c => c.Identifier)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithError(MovementErrors.IdentifierRequired)
            .MaximumLength(Movement.MaxIdentifierLength)
            .WithError(MovementErrors.IdentifierTooLong(Movement.MaxIdentifierLength));
        
        RuleFor(c => c.Amount)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0).WithError(MoneyErrors.MustBePositive)
            .Must(a => decimal.Round(a, Money.DecimalPlaces) == a)
            .WithError(MoneyErrors.TooManyDecimalPlaces(Money.DecimalPlaces));
    }
}