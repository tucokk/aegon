using Aegon.Common.Domain;
using FluentValidation;

namespace Aegon.Modules.Accounts.Application.Abstractions.Validation;

public static class ValidationExtensions
{
    extension<T, TProperty>(IRuleBuilderOptions<T, TProperty> rule)
    {
        public IRuleBuilderOptions<T, TProperty> WithError(Error error) =>
            rule.WithErrorCode(error.Code).WithMessage(error.Description);
    }
}