namespace Aegon.Modules.Bacen.Features.Catalog;

internal sealed class CatalogOptions
{
    public const string SectionName = "Bacen:Catalog";

    public string[] In { get; init; } = [];

    public string[] Out { get; init; } = [];
}
