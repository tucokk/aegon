using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Example.Application.Items.GetItem;

public sealed record GetItemQuery(Guid ItemId) : IQuery<ItemResponse>;
