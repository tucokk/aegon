using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Streams;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class OutboundStreamTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public void Open_Should_StartWithACurrentTokenAndNoPreviousOne()
    {
        // Act
        var stream = OutboundStream.Open(Ispb.Create("99999010").Value, UtcNow);

        // Assert
        stream.Status.ShouldBe(OutboundStreamStatus.Open);
        stream.CurrentToken.Length.ShouldBe(PullToken.Length);
        stream.PreviousToken.ShouldBeNull();
        stream.IsOpen(UtcNow, IdleTimeout).ShouldBeTrue();
    }

    [Fact]
    public void Advance_Should_KeepTheCurrentTokenAsPrevious()
    {
        // Arrange
        var stream = OutboundStream.Open(Ispb.Create("99999010").Value, UtcNow);
        string token = stream.CurrentToken;

        // Act
        stream.Advance(UtcNow.AddSeconds(5));

        // Assert
        stream.PreviousToken.ShouldBe(token);
        stream.CurrentToken.ShouldNotBe(token);
        stream.LastActivityAtUtc.ShouldBe(UtcNow.AddSeconds(5));
    }

    [Fact]
    public void IsOpen_Should_BeFalse_WhenIdleLongerThanTheTimeout()
    {
        // Arrange
        var stream = OutboundStream.Open(Ispb.Create("99999010").Value, UtcNow);

        // Act & Assert
        stream.IsOpen(UtcNow.Add(IdleTimeout), IdleTimeout).ShouldBeTrue();
        stream.IsOpen(UtcNow.Add(IdleTimeout).AddTicks(1), IdleTimeout).ShouldBeFalse();
    }

    [Fact]
    public void Close_Should_MakeTheStreamNotOpen()
    {
        // Arrange
        var stream = OutboundStream.Open(Ispb.Create("99999010").Value, UtcNow);

        // Act
        stream.Close(UtcNow);

        // Assert
        stream.Status.ShouldBe(OutboundStreamStatus.Closed);
        stream.IsOpen(UtcNow, IdleTimeout).ShouldBeFalse();
    }

    [Fact]
    public void PullToken_Should_BeRandomHex()
    {
        // Act
        string first = PullToken.New();
        string second = PullToken.New();

        // Assert
        first.ShouldMatch("^[0-9a-f]{32}$");
        first.ShouldNotBe(second);
    }
}
