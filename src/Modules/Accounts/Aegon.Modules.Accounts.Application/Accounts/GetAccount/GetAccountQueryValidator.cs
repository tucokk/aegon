using FluentValidation;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

internal sealed class GetAccountQueryValidator : AbstractValidator<GetAccountQuery>
{
    public GetAccountQueryValidator()
    {
        RuleFor(query => query.AccountId)
            .NotEmpty();
    }
}
