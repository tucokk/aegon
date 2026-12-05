using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Example.Application.Abstractions.Data;
using Aegon.Modules.Example.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Example.Application.Items.GetItem;

internal sealed class GetItemQueryHandler(IApplicationDbContext dbContext) : IQueryHandler<GetItemQuery, ItemResponse>
{
    public async Task<Result<ItemResponse>> Handle(GetItemQuery request, CancellationToken cancellationToken)
    {
        ItemResponse? response = await dbContext.Items
            .AsNoTracking()
            .Where(item => item.Id == request.ItemId)
            .Select(item => new ItemResponse(item.Id, item.Name, item.Description, item.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (response is null)
        {
            return ItemErrors.NotFound(request.ItemId);
        }

        return response;
    }
}
