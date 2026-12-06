using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.UnitTests.Abstractions;

/// <summary>
/// A lightweight in-memory <see cref="DbContext"/> that implements the Application abstractions
/// so handlers can be unit tested without referencing the Infrastructure layer.
/// Add a <see cref="DbSet{TEntity}"/> here for each entity the handlers need.
/// </summary>
public sealed class TestDbContext(DbContextOptions<TestDbContext> options)
    : DbContext(options), IApplicationDbContext, IUnitOfWork
{
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<AccountMovement> AccountMovements { get; set; }
    public DbSet<Reservation> Reservations { get; set; }
}
