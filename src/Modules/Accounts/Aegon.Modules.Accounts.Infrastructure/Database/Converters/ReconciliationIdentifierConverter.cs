using Aegon.Modules.Accounts.Domain.Common;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aegon.Modules.Accounts.Infrastructure.Database.Converters;

internal sealed class ReconciliationIdentifierConverter()
    : ValueConverter<ReconciliationIdentifier, string>(
        identifier => identifier.Value,
        value => ReconciliationIdentifier.Create(value).Value);
