namespace Aegon.Modules.Example.Application.Items.GetItem;

public sealed record ItemResponse(Guid Id, string Name, string? Description, DateTime CreatedAtUtc);
