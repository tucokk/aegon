using Aegon.Modules.Bacen.Domain;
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
        InboundMessage message = InboundMessage.Receive(Ispb.Create("99999010").Value, content, UtcNow);

        // Assert
        message.Id.ShouldNotBe(Guid.Empty);
        message.Ispb.Value.ShouldBe("99999010");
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
        InboundMessage first = InboundMessage.Receive(Ispb.Create("99999010").Value, content, UtcNow);
        InboundMessage second = InboundMessage.Receive(Ispb.Create("99999010").Value, content, UtcNow);

        // Assert
        first.ResourceId.ShouldNotBe(second.ResourceId);
    }

    [Fact]
    public void Receive_Should_RaiseTheReceivedEvent()
    {
        // Act
        InboundMessage message = InboundMessage.Receive(Ispb.Create("99999010").Value, "<Envelope/>"u8.ToArray(), UtcNow);

        // Assert
        message.DomainEvents.OfType<InboundMessageReceivedDomainEvent>().Single().InboundMessageId.ShouldBe(message.Id);
    }

    [Fact]
    public void Accept_Should_MarkTheMessageAsAccepted()
    {
        // Arrange
        InboundMessage message = InboundMessage.Receive(Ispb.Create("99999010").Value, "<Envelope/>"u8.ToArray(), UtcNow);

        // Act
        var result = message.Accept("pacs.008.spi.1.16", UtcNow.AddSeconds(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        message.Status.ShouldBe(InboundMessageStatus.Accepted);
        message.Definition.ShouldBe("pacs.008.spi.1.16");
        message.ProcessedAtUtc.ShouldBe(UtcNow.AddSeconds(1));
        message.DomainEvents.OfType<InboundMessageAcceptedDomainEvent>().Single().Definition.ShouldBe("pacs.008.spi.1.16");
    }

    [Fact]
    public void Reject_Should_MarkTheMessageAsRejected()
    {
        // Arrange
        InboundMessage message = InboundMessage.Receive(Ispb.Create("99999010").Value, "<Envelope/>"u8.ToArray(), UtcNow);

        // Act
        var result = message.Reject(null, UtcNow.AddSeconds(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        message.Status.ShouldBe(InboundMessageStatus.Rejected);
        message.ProcessedAtUtc.ShouldBe(UtcNow.AddSeconds(1));
        message.DomainEvents.OfType<InboundMessageAcceptedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void Reject_Should_Fail_WhenTheMessageWasAlreadyProcessed()
    {
        // Arrange
        InboundMessage message = InboundMessage.Receive(Ispb.Create("99999010").Value, "<Envelope/>"u8.ToArray(), UtcNow);
        message.Accept("pacs.008.spi.1.16", UtcNow);

        // Act
        var result = message.Reject(null, UtcNow.AddSeconds(1));

        // Assert
        result.Error.ShouldBe(InboundMessageErrors.AlreadyProcessed);
        message.Status.ShouldBe(InboundMessageStatus.Accepted);
        message.ProcessedAtUtc.ShouldBe(UtcNow);
    }
}
