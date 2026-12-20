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

    [Fact]
    public void Receive_Should_RaiseTheReceivedEvent()
    {
        // Act
        InboundMessage message = InboundMessage.Receive("99999010", "<Envelope/>"u8.ToArray(), UtcNow);

        // Assert
        message.DomainEvents.OfType<InboundMessageReceivedDomainEvent>().Single().InboundMessageId.ShouldBe(message.Id);
    }

    [Fact]
    public void Accept_Should_MarkTheMessageAsAccepted()
    {
        // Arrange
        InboundMessage message = InboundMessage.Receive("99999010", "<Envelope/>"u8.ToArray(), UtcNow);

        // Act
        var result = message.Accept(UtcNow.AddSeconds(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        message.Status.ShouldBe(InboundMessageStatus.Accepted);
        message.ProcessedAtUtc.ShouldBe(UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Reject_Should_MarkTheMessageAsRejected()
    {
        // Arrange
        InboundMessage message = InboundMessage.Receive("99999010", "<Envelope/>"u8.ToArray(), UtcNow);

        // Act
        var result = message.Reject(UtcNow.AddSeconds(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        message.Status.ShouldBe(InboundMessageStatus.Rejected);
        message.ProcessedAtUtc.ShouldBe(UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Reject_Should_Fail_WhenTheMessageWasAlreadyProcessed()
    {
        // Arrange
        InboundMessage message = InboundMessage.Receive("99999010", "<Envelope/>"u8.ToArray(), UtcNow);
        message.Accept(UtcNow);

        // Act
        var result = message.Reject(UtcNow.AddSeconds(1));

        // Assert
        result.Error.ShouldBe(InboundMessageErrors.AlreadyProcessed);
        message.Status.ShouldBe(InboundMessageStatus.Accepted);
        message.ProcessedAtUtc.ShouldBe(UtcNow);
    }
}
