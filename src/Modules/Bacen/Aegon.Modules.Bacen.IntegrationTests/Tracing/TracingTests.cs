using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Aegon.Common.Application.Tracing;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.IntegrationTests.Payments;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.IntegrationTests.Tracing;

public sealed class TracingTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory), IDisposable
{
    private const string Aegon = "99999010";
    private const string Psp = IntegrationTestWebAppFactory.SimulatedPspIspb;

    private readonly ConcurrentBag<Activity> _spans = [];
    private ActivityListener? _listener;

    [Fact]
    public async Task Payment_Should_StayInTheTraceOfTheOrder_UntilTheSettlement()
    {
        // Arrange
        ActivityTraceId traceId = ActivityTraceId.CreateRandom();
        Listen();

        await WithDbContextAsync(db =>
        {
            db.PiAccounts.Add(PiAccount.Open(Participant(Aegon), 1000m, active: true, DateTime.UtcNow));
            db.PiAccounts.Add(PiAccount.Open(Participant(Psp), 0m, active: true, DateTime.UtcNow));

            return db.SaveChangesAsync();
        });

        string endToEndId = PaymentMessages.NewEndToEndId(Aegon);
        var body = new StringContent(PaymentMessages.CreditTransfer(Aegon, endToEndId, Aegon, Psp, 150m), Encoding.UTF8);
        body.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/v1/in/{Aegon}/msgs") { Content = body };
        request.Headers.Add("traceparent", $"00-{traceId}-{ActivitySpanId.CreateRandom()}-01");

        // Act
        HttpResponseMessage response = await IcomClient.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        await RunProcessOutboxJobUntilIdleAsync();

        // Assert
        Payment payment = await WithDbContextAsync(db => db.Payments.AsNoTracking().SingleAsync());
        payment.Status.ShouldBe(PaymentStatus.Settled);

        List<string?> traceContexts = await WithDbContextAsync(db => db.Database
            .SqlQueryRaw<string?>("SELECT trace_context AS \"Value\" FROM bacen.outbox_messages")
            .ToListAsync());
        traceContexts.ShouldNotBeEmpty();
        traceContexts.ShouldAllBe(context => context != null && context.StartsWith($"00-{traceId}-"));

        string[] handlers = _spans
            .Where(span => span.TraceId == traceId)
            .Select(span => span.DisplayName)
            .ToArray();
        handlers.ShouldContain("Bacen ValidateMessage.Handler");
        handlers.ShouldContain("Bacen ProcessCreditTransfer.Handler");
        handlers.ShouldContain("Bacen ConsumeMessage.Handler");
        handlers.ShouldContain("Bacen ProcessPaymentStatusReport.Handler");
    }

    public void Dispose() => _listener?.Dispose();

    // The tests export nothing: this listener turns the Aegon spans on and keeps them
    private void Listen()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == AegonActivitySource.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => _spans.Add(activity)
        };

        ActivitySource.AddActivityListener(_listener);
    }
}
