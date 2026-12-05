using Aegon.Modules.Example.Application.Abstractions.Data;
using Aegon.Modules.Example.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Example.Application.UnitTests.Abstractions;

/// <summary>
/// A lightweight in-memory <see cref="DbContext"/> that implements the Application abstractions
/// so handlers can be unit tested without referencing the Infrastructure layer.
/// </summary>
public sealed class TestDbContext(DbContextOptions<TestDbContext> options)
    : DbContext(options), IApplicationDbContext, IUnitOfWork
{
    public DbSet<Item> Items { get; set; }
}
