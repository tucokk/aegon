using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    public const string Schema = "accounts";
    
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<AccountMovement> AccountMovements { get; set; }
    public DbSet<Reservation> Reservations { get; set; }
}
