using Aegon.Common.Application.Clock;
using Aegon.Modules.Bacen.Features.Failures;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Aegon.Modules.Bacen.UnitTests.Features.Failures;

public sealed class TokenBucketTests
{
    private const string Ispb = "99999010";

    private static readonly DateTime UtcNow = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);

    private readonly IDateTimeProvider _clock = Substitute.For<IDateTimeProvider>();

    public TokenBucketTests() => _clock.UtcNow.Returns(UtcNow);

    [Fact]
    public void TryConsume_Should_Accept_WhenTheBucketIsOff()
    {
        // Arrange
        TokenBucket bucket = Bucket(enabled: false, capacity: 0m, refill: 0m);

        // Act & Assert
        bucket.TryConsume(Ispb, 100m, out _).ShouldBeTrue();
    }

    [Fact]
    public void TryConsume_Should_LetTheBalanceGoNegative()
    {
        // Arrange
        TokenBucket bucket = Bucket(capacity: 5m, refill: 1m);

        // Act
        bool multipart = bucket.TryConsume(Ispb, 10m, out _);
        bool next = bucket.TryConsume(Ispb, 1m, out TimeSpan retryAfter);

        // Assert: 5 - 10 = -5, still zero after 5 s and positive after 6 s
        multipart.ShouldBeTrue();
        next.ShouldBeFalse();
        retryAfter.ShouldBe(TimeSpan.FromSeconds(6));
    }

    [Fact]
    public void TryConsume_Should_Refuse_WhenTheBalanceIsZero()
    {
        // Arrange
        TokenBucket bucket = Bucket(capacity: 1m, refill: 750m);
        bucket.TryConsume(Ispb, 1m, out _);

        // Act
        bool accepted = bucket.TryConsume(Ispb, 0.2m, out TimeSpan retryAfter);

        // Assert: Retry-After is never 0
        accepted.ShouldBeFalse();
        retryAfter.ShouldBe(TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void TryConsume_Should_RefillOverTimeUpToTheCapacity()
    {
        // Arrange
        TokenBucket bucket = Bucket(capacity: 3750m, refill: 750m);
        bucket.TryConsume(Ispb, 3750m, out _);

        // Act
        _clock.UtcNow.Returns(UtcNow.AddSeconds(1));
        bool afterOneSecond = bucket.TryConsume(Ispb, 750m, out _);
        bool empty = bucket.TryConsume(Ispb, 1m, out _);

        _clock.UtcNow.Returns(UtcNow.AddHours(1));
        bool full = bucket.TryConsume(Ispb, 3750m, out _);
        bool overCapacity = bucket.TryConsume(Ispb, 1m, out _);

        // Assert
        afterOneSecond.ShouldBeTrue();
        empty.ShouldBeFalse();
        full.ShouldBeTrue();
        overCapacity.ShouldBeFalse();
    }

    [Fact]
    public void TryConsume_Should_KeepABalancePerParticipant()
    {
        // Arrange
        TokenBucket bucket = Bucket(capacity: 1m, refill: 1m);
        bucket.TryConsume(Ispb, 1m, out _);

        // Act & Assert
        bucket.TryConsume("99999020", 1m, out _).ShouldBeTrue();
    }

    [Fact]
    public void TryConsume_Should_ChargeTwoTenthsPerStatusReport()
    {
        // Arrange: five pacs.002 operations cost what one pacs.008 does
        TokenBucket bucket = Bucket(capacity: 1m, refill: 1m);

        // Act
        bool[] reports = Enumerable.Range(0, 5).Select(_ => bucket.TryConsume(Ispb, 0.2m, out TimeSpan _)).ToArray();
        bool sixth = bucket.TryConsume(Ispb, 0.2m, out _);

        // Assert
        reports.ShouldAllBe(accepted => accepted);
        sixth.ShouldBeFalse();
    }

    private TokenBucket Bucket(decimal capacity, decimal refill, bool enabled = true) =>
        new(
            Options.Create(new FailureOptions
            {
                TokenBucket = new FailureOptions.TokenBucketOptions
                {
                    Enabled = enabled,
                    Capacity = capacity,
                    RefillPerSecond = refill
                }
            }),
            _clock);
}
