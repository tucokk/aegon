using System;
using System.Threading;
using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Example.Application.Abstractions.Data;
using Aegon.Modules.Example.Domain.Items;

namespace Aegon.Modules.Example.Application.Items.CreateItem;

internal sealed class CreateItemCommandHandler(
    IApplicationDbContext dbContext,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<CreateItemCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        Result<Item> itemResult = Item.Create(request.Name, request.Description, dateTimeProvider.UtcNow);
        if (!itemResult.TryGetValue(out Item item, out Error error))
        {
            return error;
        }

        dbContext.Items.Add(item);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return item.Id;
    }
}
