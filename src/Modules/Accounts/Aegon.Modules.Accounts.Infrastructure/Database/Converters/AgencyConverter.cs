using Aegon.Modules.Accounts.Domain.Accounts;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aegon.Modules.Accounts.Infrastructure.Database.Converters;

internal sealed class AgencyConverter()
    : ValueConverter<Agency, string>(
        agency => agency.Value,
        value => Agency.Create(value).Value);
