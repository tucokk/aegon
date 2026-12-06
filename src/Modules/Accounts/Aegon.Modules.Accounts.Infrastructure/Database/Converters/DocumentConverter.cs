using Aegon.Modules.Accounts.Domain.Common;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aegon.Modules.Accounts.Infrastructure.Database.Converters;

internal sealed class DocumentConverter()
    : ValueConverter<Document, string>(
        document => document.Value,
        value => Document.Create(value).Value);
