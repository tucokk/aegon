using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Features.Payments;
using Aegon.Modules.Bacen.IntegrationTests.Payments;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Bacen.IntegrationTests.Failures;

// Each test turns its failure on in a factory of its own, over the same database
public sealed class SimulatedFailureTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Payer = "99999010";
    private const string Receiver = "99999020";
    private const string Start = $"api/v1/out/{Payer}/stream/start";

    private static readonly XNamespace Pacs002 = "https://www.bcb.gov.br/pi/pacs.002/1.18";
    private static readonly XNamespace Admi002 = "https://www.bcb.gov.br/pi/admi.002/1.5";

    [Fact]
    public async Task Icom_Should_DelayTheAnswer_WhenLatencyIsOn()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("LatencyInMilliseconds", "400"));
        HttpClient icom = IcomClientOf(failing);

        // Act
        var watch = Stopwatch.StartNew();
        HttpResponseMessage response = await icom.GetAsync("api/v1/in/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        watch.ElapsedMilliseconds.ShouldBeGreaterThanOrEqualTo(400);
    }

    [Fact]
    public async Task Icom_Should_Return503WithoutRecording_WhenUnavailable()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("UnavailableRate", "1"));
        HttpClient icom = IcomClientOf(failing);

        // Act
        HttpResponseMessage response = await icom.PostAsync(
            $"api/v1/in/{Payer}/msgs",
            Xml(PaymentMessages.CreditTransfer(Payer, PaymentMessages.NewEndToEndId(Payer), Payer, Receiver, 10m)));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.ServiceUnavailable, "service-unavailable");
        (await WithDbContextAsync(db => db.InboundMessages.CountAsync())).ShouldBe(0);
    }

    [Fact]
    public async Task Simulator_Should_KeepAnswering_WhenTheIcomIsUnavailable()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("UnavailableRate", "1"));

        // Act
        HttpResponseMessage response = await IcomClientOf(failing).GetAsync($"api/v1/simulator/pi-accounts/{Payer}");

        // Assert
        response.StatusCode.ShouldNotBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Post_Should_Return429WithRetryAfter_WhenTheTokensRunOut()
    {
        // Arrange: a pacs.008 costs 1, so the first post leaves the balance at -0.5
        using WebApplicationFactory<Program> failing = WithFailures(
            ("TokenBucket:Enabled", "true"),
            ("TokenBucket:Capacity", "0.5"),
            ("TokenBucket:RefillPerSecond", "0.1"));
        HttpClient icom = IcomClientOf(failing);

        HttpResponseMessage first = await icom.PostAsync($"api/v1/in/{Payer}/msgs", NewOrder());

        // Act
        HttpResponseMessage second = await icom.PostAsync($"api/v1/in/{Payer}/msgs", NewOrder());

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        await ShouldBeProblemAsync(second, HttpStatusCode.TooManyRequests, "too-many-requests");
        second.Headers.RetryAfter!.Delta.ShouldBe(TimeSpan.FromSeconds(5));
        (await WithDbContextAsync(db => db.InboundMessages.CountAsync())).ShouldBe(1);
    }

    [Fact]
    public async Task Stream_Should_DeliverAConfirmedMessageAgainWithTheSameResourceId_WhenRedeliveryIsOn()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("RedeliveryRate", "1"));
        HttpClient icom = IcomClientOf(failing);
        OutboundMessage message = await EnqueueAsync("<A/>");

        HttpResponseMessage first = await icom.GetAsync(Start);

        // Act
        HttpResponseMessage again = await icom.GetAsync(PullNext(first));
        HttpResponseMessage last = await icom.GetAsync(PullNext(again));

        // Assert
        ResourceIdOf(first).ShouldBe(message.ResourceId.Value);
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
        ResourceIdOf(again).ShouldBe(message.ResourceId.Value);

        // Only once per message
        last.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        OutboundMessage read = await WithDbContextAsync(db =>
            db.OutboundMessages.AsNoTracking().SingleAsync(m => m.Id == message.Id));
        read.Status.ShouldBe(OutboundMessageStatus.Read);
        read.ReturnedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Timeout_Should_RejectWithAb03AndTellBothParticipants()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("SettlementTimeoutInSeconds", "40"));
        await OpenAccountsAsync();
        string endToEndId = await InitiateAsync(failing, DateTime.UtcNow.AddSeconds(-41));

        // Act
        await RejectOverduePaymentsAsync(failing);

        // Assert
        Payment payment = await GetPaymentAsync(endToEndId);
        payment.Status.ShouldBe(PaymentStatus.Rejected);
        payment.RejectionReason.ShouldBe(PaymentRejectionReason.SettlementTimeout);

        PiAccount payer = await GetAccountAsync(Payer);
        payer.Balance.ShouldBe(1000m);
        payer.BlockedAmount.ShouldBe(0m);

        ShouldBeAb03((await ReceivedByAsync(Payer)).Single());
        ShouldBeAb03((await ReceivedByAsync(Receiver)).Single());
    }

    [Fact]
    public async Task Timeout_Should_KeepThePayment_WhileWithinTheLimit()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("SettlementTimeoutInSeconds", "40"));
        await OpenAccountsAsync();
        string endToEndId = await InitiateAsync(failing, DateTime.UtcNow.AddSeconds(-30));

        // Act
        await RejectOverduePaymentsAsync(failing);

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.AwaitingReceiver);
        (await ReceivedByAsync(Payer)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Timeout_Should_DoNothing_WhenItIsOff()
    {
        // Arrange
        await OpenAccountsAsync();
        string endToEndId = await InitiateAsync(Factory, DateTime.UtcNow.AddMinutes(-5));

        // Act
        await RejectOverduePaymentsAsync(Factory);

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.AwaitingReceiver);
    }

    [Fact]
    public async Task LateAnswer_Should_GetTheAb03Again_WhenThePaymentWasRejectedByTheTimeout()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("SettlementTimeoutInSeconds", "40"));
        await OpenAccountsAsync();
        string endToEndId = await InitiateAsync(failing, DateTime.UtcNow.AddSeconds(-41));
        await RejectOverduePaymentsAsync(failing);
        await ClearOutboundAsync();

        // Act
        await SendAsync(failing, Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));

        // Assert
        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.Rejected);
        (await GetAccountAsync(Receiver)).Balance.ShouldBe(0m);
        ShouldBeAb03((await ReceivedByAsync(Receiver)).Single());
        (await ReceivedByAsync(Payer)).ShouldBeEmpty();
    }

    [Fact]
    public async Task LateAnswer_Should_NotSettle_WhenItArrivesAfterTheLimitBeforeTheJob()
    {
        // Arrange
        using WebApplicationFactory<Program> failing = WithFailures(("SettlementTimeoutInSeconds", "40"));
        await OpenAccountsAsync();
        string endToEndId = await InitiateAsync(failing, DateTime.UtcNow.AddSeconds(-41));

        // Act
        await SendAsync(failing, Receiver, PaymentMessages.StatusReport(Receiver, endToEndId, "ACSP"));

        // Assert
        Payment payment = await GetPaymentAsync(endToEndId);
        payment.Status.ShouldBe(PaymentStatus.Rejected);
        payment.RejectionReason.ShouldBe(PaymentRejectionReason.SettlementTimeout);
        (await GetAccountAsync(Payer)).Balance.ShouldBe(1000m);

        ShouldBeAb03((await ReceivedByAsync(Payer)).Single());
        List<XDocument> toReceiver = await ReceivedByAsync(Receiver);
        ShouldBeAb03(toReceiver.Single());
        toReceiver.ShouldAllBe(d => d.Root!.Name.Namespace != Admi002);
    }

    [Fact]
    public async Task Icom_Should_Answer_WhenTheHostComesWithoutThePort()
    {
        // Arrange: the PSP reaches the ICOM port with "Host: localhost" (section 2.1.6)
        using WebApplicationFactory<Program> onIcomPort = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddTransient<IStartupFilter, IcomConnection>()));
        HttpClient client = onIcomPort.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost")
        });

        // Act
        HttpResponseMessage response = await client.GetAsync("api/v1/in/catalog");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private WebApplicationFactory<Program> WithFailures(params (string Key, string Value)[] settings) =>
        Factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(configuration =>
            configuration.AddInMemoryCollection(settings.ToDictionary(
                s => $"Bacen:Failures:{s.Key}",
                s => (string?)s.Value))));

    private static HttpClient IcomClientOf(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"http://localhost:{IntegrationTestWebAppFactory.IcomPort}")
        });

    private async Task<string> InitiateAsync(WebApplicationFactory<Program> factory, DateTime acceptedAtUtc)
    {
        string endToEndId = PaymentMessages.NewEndToEndId(Payer);
        await SendAsync(factory, Payer, PaymentMessages.CreditTransfer(
            Payer, endToEndId, Payer, Receiver, 150m, acceptedAtUtc: acceptedAtUtc));

        (await GetPaymentAsync(endToEndId)).Status.ShouldBe(PaymentStatus.AwaitingReceiver);
        await ClearOutboundAsync();

        return endToEndId;
    }

    private async Task SendAsync(WebApplicationFactory<Program> factory, string ispb, string content)
    {
        HttpResponseMessage response = await IcomClientOf(factory).PostAsync($"api/v1/in/{ispb}/msgs", Xml(content));
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        await RunProcessOutboxJobUntilIdleAsync(factory.Services);
    }

    private static async Task RejectOverduePaymentsAsync(WebApplicationFactory<Program> factory)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        (await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RejectOverduePayments.Command()))
            .IsSuccess.ShouldBeTrue();
    }

    private Task OpenAccountsAsync() =>
        WithDbContextAsync(db =>
        {
            db.PiAccounts.Add(PiAccount.Open(Participant(Payer), 1000m, active: true, DateTime.UtcNow));
            db.PiAccounts.Add(PiAccount.Open(Participant(Receiver), 0m, active: true, DateTime.UtcNow));

            return db.SaveChangesAsync();
        });

    private Task<OutboundMessage> EnqueueAsync(string content) =>
        WithDbContextAsync(async db =>
        {
            var message = OutboundMessage.Enqueue(Participant(Payer), null, Encoding.UTF8.GetBytes(content), DateTime.UtcNow);
            db.OutboundMessages.Add(message);
            await db.SaveChangesAsync();

            return message;
        });

    private Task<Payment> GetPaymentAsync(string endToEndId) =>
        WithDbContextAsync(db => db.Payments
            .AsNoTracking()
            .SingleAsync(p => p.EndToEndIdentifier == EndToEndIdentifier.Create(endToEndId).Value));

    private Task<PiAccount> GetAccountAsync(string ispb) =>
        WithDbContextAsync(db => db.PiAccounts.AsNoTracking().SingleAsync(a => a.Ispb == Participant(ispb)));

    private async Task<List<XDocument>> ReceivedByAsync(string ispb)
    {
        List<OutboundMessage> messages = await WithDbContextAsync(db => db.OutboundMessages
            .AsNoTracking()
            .Where(m => m.Ispb == Participant(ispb))
            .OrderBy(m => m.Sequence)
            .ToListAsync());

        return messages.Select(m => XDocument.Load(new MemoryStream(m.Content))).ToList();
    }

    private Task ClearOutboundAsync() =>
        WithDbContextAsync(db => db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE bacen.outbound_messages;"));

    private static void ShouldBeAb03(XDocument document)
    {
        document.Descendants(Pacs002 + "TxSts").Single().Value.ShouldBe("RJCT");
        document.Descendants(Pacs002 + "Cd").Single().Value.ShouldBe("AB03");
    }

    private static StringContent NewOrder() =>
        Xml(PaymentMessages.CreditTransfer(Payer, PaymentMessages.NewEndToEndId(Payer), Payer, Receiver, 10m));

    private static StringContent Xml(string message)
    {
        var content = new StringContent(message, Encoding.UTF8);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");

        return content;
    }

    private static string PullNext(HttpResponseMessage response) =>
        response.Headers.GetValues("PI-Pull-Next").Single();

    private static string ResourceIdOf(HttpResponseMessage response) =>
        response.Headers.GetValues("PI-ResourceId").Single();

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string type)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+xml");
        (await GetProblemTypeAsync(response)).ShouldBe($"https://icom.pi.rsfn.net.br/api/v1/error/{type}");
    }

    // TestServer has no socket: the connection is set as if it came to the ICOM port
    private sealed class IcomConnection : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.LocalPort = IntegrationTestWebAppFactory.IcomPort;
                return nextMiddleware(context);
            });

            next(app);
        };
    }
}
