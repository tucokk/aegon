using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Features.Streams;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Bacen.IntegrationTests.Streams;

public sealed class StreamTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Ispb = "99999010";
    private const string Start = $"api/v1/out/{Ispb}/stream/start";

    [Fact]
    public async Task Start_Should_Return204WithPullNext_WhenThereIsNoMessage()
    {
        // Act
        HttpResponseMessage response = await IcomClient.GetAsync(Start);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        PullNext(response).ShouldStartWith($"/api/v1/out/{Ispb}/stream/");
        response.Headers.Contains("PI-ResourceId").ShouldBeFalse();
    }

    [Fact]
    public async Task Start_Should_ReturnTheOldestMessage()
    {
        // Arrange
        OutboundMessage first = await EnqueueAsync("<First/>");
        await EnqueueAsync("<Second/>");

        // Act
        HttpResponseMessage response = await IcomClient.GetAsync(Start);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.ToString().ShouldBe("application/xml; charset=utf-8");
        ResourceIdOf(response).ShouldBe(first.ResourceId.Value);
        (await response.Content.ReadAsStringAsync()).ShouldBe("<First/>");
        PullNext(response).ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Start_Should_ReturnAMessageEnqueuedWhileWaiting()
    {
        // Act
        Task<HttpResponseMessage> waiting = IcomClient.GetAsync(Start);
        await Task.Delay(IntegrationTestWebAppFactory.StreamWaitInMilliseconds / 4);
        OutboundMessage message = await EnqueueAsync("<Late/>");
        HttpResponseMessage response = await waiting;

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ResourceIdOf(response).ShouldBe(message.ResourceId.Value);
    }

    [Fact]
    public async Task Start_Should_ReturnUpToTenParts_WhenMultipart()
    {
        // Arrange
        for (int i = 0; i < OutboundStream.MaxMessagesPerRead + 1; i++)
        {
            await EnqueueAsync($"<M{i}/>");
        }

        // Act
        HttpResponseMessage response = await IcomClient.SendAsync(Get(Start, "multipart/mixed"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains("PI-ResourceId").ShouldBeFalse();

        List<(string ResourceId, string ContentType, string Body)> parts = await ReadPartsAsync(response);
        parts.Count.ShouldBe(OutboundStream.MaxMessagesPerRead);
        parts.ShouldAllBe(p => p.ContentType == "application/xml; charset=utf-8" && ResourceId.IsValid(p.ResourceId));
        parts[0].Body.ShouldBe("<M0/>");
    }

    [Fact]
    public async Task Start_Should_KeepMultipart_WhenThereIsOnlyOneMessage()
    {
        // Arrange
        OutboundMessage message = await EnqueueAsync("<Only/>");

        // Act
        HttpResponseMessage response = await IcomClient.SendAsync(Get(Start, "multipart/mixed"));

        // Assert
        List<(string ResourceId, string ContentType, string Body)> parts = await ReadPartsAsync(response);
        parts.ShouldHaveSingleItem().ResourceId.ShouldBe(message.ResourceId.Value);
    }

    [Fact]
    public async Task Start_Should_NotDeliverTheSameMessageToTwoStreams()
    {
        // Arrange
        await EnqueueAsync("<A/>");
        await EnqueueAsync("<B/>");

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(IcomClient.GetAsync(Start), IcomClient.GetAsync(Start));

        // Assert
        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.OK);
        ResourceIdOf(responses[0]).ShouldNotBe(ResourceIdOf(responses[1]));
    }

    [Fact]
    public async Task Start_Should_CompressTheAnswer_WhenGzipIsAccepted()
    {
        // Arrange
        await EnqueueAsync("<Zipped/>");
        HttpRequestMessage request = Get(Start);
        request.Headers.AcceptEncoding.ParseAdd("gzip");

        // Act
        HttpResponseMessage response = await IcomClient.SendAsync(request);

        // Assert
        response.Content.Headers.ContentEncoding.ShouldBe(["gzip"]);
        await using var gzip = new GZipStream(await response.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
        (await new StreamReader(gzip).ReadToEndAsync()).ShouldBe("<Zipped/>");
    }

    [Fact]
    public async Task Start_Should_Return406_WhenTheAcceptIsNotSupported()
    {
        // Act
        HttpResponseMessage response = await IcomClient.SendAsync(Get(Start, "application/json"));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.NotAcceptable, "not-acceptable");
        (await WithDbContextAsync(db => db.OutboundStreams.CountAsync())).ShouldBe(0);
    }

    [Fact]
    public async Task Start_Should_Return429_WhenTheIspbHasTooManyOpenStreams()
    {
        // Arrange
        await WithDbContextAsync(db =>
        {
            for (int i = 0; i < 6; i++)
            {
                db.OutboundStreams.Add(OutboundStream.Open(Participant(Ispb), DateTime.UtcNow));
            }

            return db.SaveChangesAsync();
        });

        // Act
        HttpResponseMessage response = await IcomClient.GetAsync(Start);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.TooManyRequests, "too-many-requests");
    }

    [Fact]
    public async Task Read_Should_ConfirmTheMessagesOfThePreviousRead()
    {
        // Arrange
        OutboundMessage message = await EnqueueAsync("<A/>");
        HttpResponseMessage first = await IcomClient.GetAsync(Start);

        // Act
        HttpResponseMessage next = await IcomClient.GetAsync(PullNext(first));

        // Assert
        next.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        PullNext(next).ShouldBe(PullNext(first));
        (await GetMessageAsync(message.Id)).Status.ShouldBe(OutboundMessageStatus.Read);
    }

    [Fact]
    public async Task Read_Should_RedeliverTheSameMessages_WhenThePreviousPullNextIsRepeated()
    {
        // Arrange
        await EnqueueAsync("<A/>");
        await EnqueueAsync("<B/>");
        HttpResponseMessage first = await IcomClient.GetAsync(Start);
        HttpResponseMessage second = await IcomClient.GetAsync(PullNext(first));

        // Act
        HttpResponseMessage retry = await IcomClient.GetAsync(PullNext(first));

        // Assert
        retry.StatusCode.ShouldBe(HttpStatusCode.OK);
        ResourceIdOf(retry).ShouldBe(ResourceIdOf(second));
        PullNext(retry).ShouldBe(PullNext(second));
    }

    [Fact]
    public async Task Read_Should_WaitForNewMessages_WhenThePreviousPullNextHasNothingToRedeliver()
    {
        // Arrange
        await EnqueueAsync("<A/>");
        HttpResponseMessage first = await IcomClient.GetAsync(Start);
        await IcomClient.GetAsync(PullNext(first));

        // Act
        Task<HttpResponseMessage> waiting = IcomClient.GetAsync(OpeningPullNext(first));
        await Task.Delay(IntegrationTestWebAppFactory.StreamWaitInMilliseconds / 4);
        OutboundMessage late = await EnqueueAsync("<Late/>");
        HttpResponseMessage response = await waiting;

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ResourceIdOf(response).ShouldBe(late.ResourceId.Value);
    }

    [Fact]
    public async Task Read_Should_ReturnTheRestToTheQueue_WhenTheRetryAcceptsFewerMessages()
    {
        // Arrange
        OutboundMessage first = await EnqueueAsync("<A/>");
        OutboundMessage second = await EnqueueAsync("<B/>");
        OutboundMessage third = await EnqueueAsync("<C/>");
        HttpResponseMessage start = await IcomClient.SendAsync(Get(Start, "multipart/mixed"));
        (await ReadPartsAsync(start)).Count.ShouldBe(3);

        // Act
        HttpResponseMessage retry = await IcomClient.SendAsync(Get(OpeningPullNext(start), "application/xml"));
        HttpResponseMessage next = await IcomClient.SendAsync(Get(PullNext(retry), "multipart/mixed"));

        // Assert
        ResourceIdOf(retry).ShouldBe(first.ResourceId.Value);
        (await ReadPartsAsync(next)).Select(p => p.ResourceId)
            .ShouldBe([second.ResourceId.Value, third.ResourceId.Value]);
        (await GetMessageAsync(first.Id)).Status.ShouldBe(OutboundMessageStatus.Read);
    }

    [Fact]
    public async Task Read_Should_KeepTheArrivalOrder_WhenMessagesAreEnqueuedTogether()
    {
        // Arrange
        string[] contents = Enumerable.Range(0, 5).Select(i => $"<M{i}/>").ToArray();
        using var batch = new MultipartContent("mixed");
        foreach (string content in contents)
        {
            var part = new StringContent(content);
            part.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");
            batch.Add(part);
        }

        await IcomClient.PostAsync($"api/v1/simulator/out/{Ispb}/msgs", batch);

        // Act
        HttpResponseMessage response = await IcomClient.SendAsync(Get(Start, "multipart/mixed"));

        // Assert
        (await ReadPartsAsync(response)).Select(p => p.Body).ShouldBe(contents);
    }

    [Fact]
    public async Task Read_Should_RedeliverWithTheSameResourceId_WhenAStreamWasAbandoned()
    {
        // Arrange
        OutboundMessage message = await EnqueueAsync("<A/>");
        await IcomClient.GetAsync(Start);
        await WithDbContextAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE bacen.outbound_messages SET delivered_at_utc = delivered_at_utc - interval '1 hour'"));

        // Act
        HttpResponseMessage response = await IcomClient.GetAsync(Start);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        ResourceIdOf(response).ShouldBe(message.ResourceId.Value);
    }

    [Fact]
    public async Task Read_Should_Return404_WhenThePullNextIsUnknown()
    {
        // Act
        HttpResponseMessage response = await IcomClient.GetAsync($"api/v1/out/{Ispb}/stream/{PullToken.New()}");

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task Read_Should_Return410_WhenTheStreamIsIdle()
    {
        // Arrange
        HttpResponseMessage first = await IcomClient.GetAsync(Start);
        await WithDbContextAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE bacen.outbound_streams SET last_activity_at_utc = last_activity_at_utc - interval '1 hour'"));

        // Act
        HttpResponseMessage response = await IcomClient.GetAsync(PullNext(first));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.Gone, "gone");
    }

    [Fact]
    public async Task Delete_Should_ConfirmTheLastReadAndCloseTheStream()
    {
        // Arrange
        OutboundMessage message = await EnqueueAsync("<A/>");
        HttpResponseMessage first = await IcomClient.GetAsync(Start);

        // Act
        HttpResponseMessage response = await IcomClient.DeleteAsync(PullNext(first));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetMessageAsync(message.Id)).Status.ShouldBe(OutboundMessageStatus.Read);
        await ShouldBeProblemAsync(await IcomClient.GetAsync(PullNext(first)), HttpStatusCode.Gone, "gone");
        await ShouldBeProblemAsync(await IcomClient.DeleteAsync(PullNext(first)), HttpStatusCode.Gone, "gone");
    }

    [Fact]
    public async Task Delete_Should_KeepTheMessagesUnconfirmed_WhenThePreviousPullNextIsUsed()
    {
        // Arrange
        await EnqueueAsync("<A/>");
        OutboundMessage second = await EnqueueAsync("<B/>");
        HttpResponseMessage first = await IcomClient.GetAsync(Start);
        await IcomClient.GetAsync(PullNext(first));

        // Act
        HttpResponseMessage response = await IcomClient.DeleteAsync(PullNext(first));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetMessageAsync(second.Id)).Status.ShouldBe(OutboundMessageStatus.Delivered);
    }

    [Fact]
    public async Task Read_Should_AnswerTheSameBatch_WhenTheSamePullNextIsReadTwiceAtOnce()
    {
        // Arrange
        await EnqueueAsync("<A/>");
        HttpResponseMessage start = await IcomClient.GetAsync(Start);
        OutboundMessage second = await EnqueueAsync("<B/>");

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(
            IcomClient.GetAsync(PullNext(start)),
            IcomClient.GetAsync(PullNext(start)));

        // Assert
        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.OK);
        responses.Select(ResourceIdOf).ShouldAllBe(id => id == second.ResourceId.Value);
        PullNext(responses[0]).ShouldBe(PullNext(responses[1]));

        HttpResponseMessage next = await IcomClient.GetAsync(PullNext(responses[0]));
        next.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await GetMessageAsync(second.Id)).Status.ShouldBe(OutboundMessageStatus.Read);
    }

    [Fact]
    public async Task Delete_Should_WaitForTheReadInProgress()
    {
        // Arrange
        HttpResponseMessage start = await IcomClient.GetAsync(Start);
        Task<HttpResponseMessage> reading = IcomClient.GetAsync(PullNext(start));
        await Task.Delay(IntegrationTestWebAppFactory.StreamWaitInMilliseconds / 4);

        // Act
        Task<HttpResponseMessage> closing = IcomClient.DeleteAsync(PullNext(start));
        await Task.Delay(IntegrationTestWebAppFactory.StreamWaitInMilliseconds / 4);
        OutboundMessage message = await EnqueueAsync("<Late/>");

        HttpResponseMessage read = await reading;
        HttpResponseMessage closed = await closing;

        // Assert
        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        ResourceIdOf(read).ShouldBe(message.ResourceId.Value);
        closed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await WithDbContextAsync(db => db.OutboundStreams.AsNoTracking().SingleAsync())).Status
            .ShouldBe(OutboundStreamStatus.Closed);
    }

    [Fact]
    public async Task Start_Should_RespectTheLimit_WhenStreamsAreOpenedAtOnce()
    {
        // Arrange
        await WithDbContextAsync(db =>
        {
            for (int i = 0; i < 5; i++)
            {
                db.OutboundStreams.Add(OutboundStream.Open(Participant(Ispb), DateTime.UtcNow));
            }

            return db.SaveChangesAsync();
        });

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => IcomClient.GetAsync(Start)));

        // Assert
        responses.Count(r => r.StatusCode == HttpStatusCode.NoContent).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests).ShouldBe(3);
    }

    [Fact]
    public async Task Stream_Should_NotAnswer_OnTheApiPort()
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync(Start);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ExpireIdleStreams_Should_ExpireOnlyTheIdleStreams()
    {
        // Arrange
        string idle = PullNext(await IcomClient.GetAsync(Start)).Split('/')[^1];
        await WithDbContextAsync(db => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE bacen.outbound_streams SET last_activity_at_utc = last_activity_at_utc - interval '1 hour' WHERE current_token = {idle}"));
        string active = PullNext(await IcomClient.GetAsync(Start)).Split('/')[^1];

        // Act
        using (IServiceScope scope = Factory.Services.CreateScope())
        {
            // The job does not read the Quartz context
            await ActivatorUtilities.CreateInstance<ExpireIdleStreams>(scope.ServiceProvider).Handle(null!);
        }

        // Assert
        (await StatusOfAsync(idle)).ShouldBe(OutboundStreamStatus.Expired);
        (await StatusOfAsync(active)).ShouldBe(OutboundStreamStatus.Open);
    }

    private Task<OutboundMessage> EnqueueAsync(string content) =>
        WithDbContextAsync(async db =>
        {
            var message = OutboundMessage.Enqueue(Participant(Ispb), null, Encoding.UTF8.GetBytes(content), DateTime.UtcNow);
            db.OutboundMessages.Add(message);
            await db.SaveChangesAsync();

            return message;
        });

    // The token stream/start itself used, which becomes the previous one after the first delivery
    private string OpeningPullNext(HttpResponseMessage start)
    {
        string current = PullNext(start).Split('/')[^1];
        string previous = WithDbContextAsync(db => db.OutboundStreams.AsNoTracking()
            .Where(s => s.CurrentToken == current)
            .Select(s => s.PreviousToken!)
            .SingleAsync()).GetAwaiter().GetResult();

        return $"/api/v1/out/{Ispb}/stream/{previous}";
    }

    private Task<OutboundStreamStatus> StatusOfAsync(string currentToken) =>
        WithDbContextAsync(db => db.OutboundStreams.AsNoTracking()
            .Where(s => s.CurrentToken == currentToken)
            .Select(s => s.Status)
            .SingleAsync());

    private Task<OutboundMessage> GetMessageAsync(Guid id) =>
        WithDbContextAsync(db => db.OutboundMessages.AsNoTracking().SingleAsync(m => m.Id == id));

    private static HttpRequestMessage Get(string uri, string? accept = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (accept is not null)
        {
            request.Headers.Accept.ParseAdd(accept);
        }

        return request;
    }

    private static string PullNext(HttpResponseMessage response) =>
        response.Headers.GetValues("PI-Pull-Next").Single();

    private static string ResourceIdOf(HttpResponseMessage response) =>
        response.Headers.GetValues("PI-ResourceId").Single();

    private static async Task<List<(string ResourceId, string ContentType, string Body)>> ReadPartsAsync(
        HttpResponseMessage response)
    {
        MediaTypeHeaderValue contentType = response.Content.Headers.ContentType!;
        contentType.MediaType.ShouldBe("multipart/mixed");

        string boundary = contentType.Parameters.Single(p => p.Name == "boundary").Value!.Trim('"');
        var reader = new MultipartReader(boundary, await response.Content.ReadAsStreamAsync());

        var parts = new List<(string, string, string)>();
        while (await reader.ReadNextSectionAsync() is { } section)
        {
            parts.Add((
                section.Headers!["PI-ResourceId"].ToString(),
                section.ContentType!,
                await new StreamReader(section.Body).ReadToEndAsync()));
        }

        return parts;
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string type)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+xml");
        (await GetProblemTypeAsync(response)).ShouldBe($"https://icom.pi.rsfn.net.br/api/v1/error/{type}");
    }
}
