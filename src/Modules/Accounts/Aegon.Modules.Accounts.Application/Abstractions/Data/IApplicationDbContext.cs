using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    public const string Schema = "accounts";
    
    public DbSet<Customer> Customers { get; }
    public DbSet<Account> Accounts { get; }
}
