using Aegon.Common.Application.Tracing;
using MassTransit.Logging;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Filters;
using Serilog.Sinks.OpenTelemetry;

namespace Aegon.Api.Telemetry;

internal static class TelemetryExtensions
{
    extension(WebApplicationBuilder builder)
    {
        // Traces and metrics by the OpenTelemetry SDK, logs by Serilog: all of them by OTLP to the same receiver
        public WebApplicationBuilder AddTelemetry()
        {
            TelemetryOptions options = builder.Configuration.GetSection(TelemetryOptions.SectionName).Get<TelemetryOptions>()
                                       ?? new TelemetryOptions();

            builder.Host.UseSerilog((context, configuration) =>
            {
                configuration.ReadFrom.Configuration(context.Configuration);

                if (options.IsEnabled)
                {
                    // The SQL is already in the PostgreSQL spans: a log per EF Core command would only repeat it
                    configuration.WriteTo.Logger(logs => logs
                        .Filter.ByExcluding(Matching.FromSource("Microsoft.EntityFrameworkCore.Database.Command"))
                        .WriteTo.OpenTelemetry(sink => ConfigureLogs(sink, options, context.HostingEnvironment)));
                }
            });

            if (!options.IsEnabled)
            {
                return builder;
            }

            OpenTelemetryBuilder telemetry = builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource
                    .AddService(options.ServiceName, serviceInstanceId: Environment.MachineName)
                    .AddAttributes([new("deployment.environment.name", builder.Environment.EnvironmentName)]))
                .WithTracing(tracing => tracing
                    .SetSampler(new ParentBasedSampler(new DropRootClientSpansSampler()))
                    .AddSource(AegonActivitySource.Name, "Npgsql", DiagnosticHeaders.DefaultListenerName)
                    .AddAspNetCoreInstrumentation(aspNetCore =>
                        aspNetCore.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(exporter => ConfigureExporter(exporter, options, "traces")));

            if (options.ExportMetrics)
            {
                telemetry.WithMetrics(metrics => metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter("System.Runtime", "Npgsql", DiagnosticHeaders.DefaultListenerName)
                    .AddOtlpExporter(exporter => ConfigureExporter(exporter, options, "metrics")));
            }

            return builder;
        }
    }

    private static void ConfigureExporter(OtlpExporterOptions exporter, TelemetryOptions options, string signal)
    {
        exporter.Endpoint = options.SignalEndpoint(signal);
        exporter.Protocol = options.Protocol;
    }

    private static void ConfigureLogs(BatchedOpenTelemetrySinkOptions sink, TelemetryOptions options, IHostEnvironment environment)
    {
        if (options.Protocol == OtlpExportProtocol.Grpc)
        {
            sink.Endpoint = options.Endpoint!;
            sink.Protocol = OtlpProtocol.Grpc;
        }
        else
        {
            sink.LogsEndpoint = options.SignalEndpoint("logs").ToString();
            sink.Protocol = OtlpProtocol.HttpProtobuf;
        }

        sink.ResourceAttributes = new Dictionary<string, object>
        {
            ["service.name"] = options.ServiceName,
            ["service.instance.id"] = Environment.MachineName,
            ["deployment.environment.name"] = environment.EnvironmentName
        };
    }
}
