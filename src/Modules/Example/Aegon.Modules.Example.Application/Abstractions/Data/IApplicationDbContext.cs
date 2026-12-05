using Aegon.Modules.Example.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Example.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<Item> Items { get; }
}
