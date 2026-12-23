using OpenTelemetry.Exporter;

namespace Aegon.Api.Telemetry;

internal sealed class TelemetryOptions
{
    public const string SectionName = "OpenTelemetry";

    public string ServiceName { get; init; } = "Aegon.Api";

    // Base URL of the OTLP receiver. Empty turns the export off.
    public string? Endpoint { get; init; }

    public OtlpExportProtocol Protocol { get; init; } = OtlpExportProtocol.Grpc;

    public bool ExportMetrics { get; init; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(Endpoint);

    // gRPC takes the base URL. Over HTTP, an endpoint set in code is used as is: the signal path goes with it.
    public Uri SignalEndpoint(string signal) =>
        Protocol == OtlpExportProtocol.Grpc
            ? new Uri(Endpoint!)
            : new Uri($"{Endpoint!.TrimEnd('/')}/v1/{signal}");
}
