using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    public const string Schema = "accounts";
}
