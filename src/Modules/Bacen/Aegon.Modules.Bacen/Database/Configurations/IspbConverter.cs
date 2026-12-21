using Aegon.Modules.Bacen.Domain;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aegon.Modules.Bacen.Database.Configurations;

internal sealed class IspbConverter() : ValueConverter<Ispb, string>(
    ispb => ispb.Value,
    value => Ispb.Create(value).Value);
