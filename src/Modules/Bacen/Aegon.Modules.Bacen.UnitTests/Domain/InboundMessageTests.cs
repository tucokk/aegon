using Aegon.Modules.Bacen.Domain.Messages;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class InboundMessageTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Receive_Should_KeepTheContentAsReceived()
    {
        // Arrange
        byte[] content = "<Envelope/>"u8.ToArray();

        // Act
        InboundMessage message = InboundMessage.Receive("99999010", content, UtcNow);

        // Assert
        message.Id.ShouldNotBe(Guid.Empty);
        message.Ispb.ShouldBe("99999010");
        message.Content.ShouldBe(content);
        message.Status.ShouldBe(InboundMessageStatus.Received);
        message.ReceivedAtUtc.ShouldBe(UtcNow);
        ResourceId.IsValid(message.ResourceId.Value).ShouldBeTrue();
    }

    [Fact]
    public void Receive_Should_GenerateANewResourceId_WhenTheSameContentIsReceivedAgain()
    {
        // Arrange
        byte[] content = "<Envelope/>"u8.ToArray();

        // Act
        InboundMessage first = InboundMessage.Receive("99999010", content, UtcNow);
        InboundMessage second = InboundMessage.Receive("99999010", content, UtcNow);

        // Assert
        first.ResourceId.ShouldNotBe(second.ResourceId);
    }
}
