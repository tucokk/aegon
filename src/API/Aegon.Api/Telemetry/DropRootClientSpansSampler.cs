using System.Diagnostics;
using OpenTelemetry.Trace;

namespace Aegon.Api.Telemetry;

// The jobs poll the database every second outside any trace. Their queries would each become a trace of a single
// client span, so a client span without a parent is dropped. Everything else, and everything inside a trace, is kept.
internal sealed class DropRootClientSpansSampler : Sampler
{
    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters) =>
        samplingParameters.Kind == ActivityKind.Client
            ? new SamplingResult(SamplingDecision.Drop)
            : new SamplingResult(SamplingDecision.RecordAndSample);
}
