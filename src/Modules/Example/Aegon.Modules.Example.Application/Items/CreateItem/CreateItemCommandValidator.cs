using FluentValidation;
using Aegon.Modules.Example.Domain.Items;

namespace Aegon.Modules.Example.Application.Items.CreateItem;

internal sealed class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(Item.NameMaxLength);
        RuleFor(command => command.Description).MaximumLength(Item.DescriptionMaxLength);
    }
}
