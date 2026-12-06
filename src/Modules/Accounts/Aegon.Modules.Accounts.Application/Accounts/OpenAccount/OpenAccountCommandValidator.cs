using FluentValidation;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

internal sealed class OpenAccountCommandValidator : AbstractValidator<OpenAccountCommand>
{
    public OpenAccountCommandValidator()
    {
        RuleFor(command => command.CustomerId)
            .NotEmpty();
    }
}
