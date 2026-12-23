using Aegon.Common.Domain;
using FluentValidation;

namespace Aegon.Modules.Bacen.Application.Abstractions;

internal static class ValidationExtensions
{
    extension<T, TProperty>(IRuleBuilderOptions<T, TProperty> rule)
    {
        public IRuleBuilderOptions<T, TProperty> WithError(Error error) =>
            rule.WithErrorCode(error.Code).WithMessage(error.Description);
    }
}
