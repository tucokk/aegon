namespace Aegon.Modules.Bacen.Icom;

internal sealed class IcomOptions
{
    public const string SectionName = "Bacen:Icom";

    public int Port { get; init; }

    public long MaxRequestBodySizeInBytes { get; init; } = 1024 * 1024;
}
