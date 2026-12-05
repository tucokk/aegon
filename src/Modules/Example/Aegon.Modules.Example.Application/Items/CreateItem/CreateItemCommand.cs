using System;
using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Example.Application.Items.CreateItem;

public sealed record CreateItemCommand(string Name, string? Description) : ICommand<Guid>;
