using System.Text;
using Aegon.Modules.Bacen.Domain.Messages;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class OutboundMessageTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Enqueue_Should_StartPendingWithAResourceId()
    {
        // Act
        var message = OutboundMessage.Enqueue("99999010", "<A/>"u8.ToArray(), UtcNow);

        // Assert
        message.Status.ShouldBe(OutboundMessageStatus.Pending);
        ResourceId.IsValid(message.ResourceId.Value).ShouldBeTrue();
        message.EnqueuedAtUtc.ShouldBe(UtcNow);
        message.StreamId.ShouldBeNull();
    }

    [Fact]
    public void Deliver_Should_KeepTheResourceId_WhenDeliveredAgain()
    {
        // Arrange
        var message = OutboundMessage.Enqueue("99999010", "<A/>"u8.ToArray(), UtcNow);
        ResourceId resourceId = message.ResourceId;
        var secondStream = Guid.NewGuid();

        // Act
        message.Deliver(Guid.NewGuid(), "token-1", UtcNow);
        message.Deliver(secondStream, "token-2", UtcNow.AddMinutes(2));

        // Assert
        message.ResourceId.ShouldBe(resourceId);
        message.Status.ShouldBe(OutboundMessageStatus.Delivered);
        message.StreamId.ShouldBe(secondStream);
        message.PullToken.ShouldBe("token-2");
        message.DeliveredAtUtc.ShouldBe(UtcNow.AddMinutes(2));
    }

    [Fact]
    public void MarkAsRead_Should_RecordWhenItWasRead()
    {
        // Arrange
        var message = OutboundMessage.Enqueue("99999010", "<A/>"u8.ToArray(), UtcNow);
        message.Deliver(Guid.NewGuid(), "token", UtcNow);

        // Act
        message.MarkAsRead(UtcNow.AddSeconds(1));

        // Assert
        message.Status.ShouldBe(OutboundMessageStatus.Read);
        message.ReadAtUtc.ShouldBe(UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Release_Should_PutTheMessageBackInTheQueueWithTheSameResourceId()
    {
        // Arrange
        var message = OutboundMessage.Enqueue("99999010", "<A/>"u8.ToArray(), UtcNow);
        ResourceId resourceId = message.ResourceId;
        message.Deliver(Guid.NewGuid(), "token", UtcNow);

        // Act
        message.Release();

        // Assert
        message.Status.ShouldBe(OutboundMessageStatus.Pending);
        message.StreamId.ShouldBeNull();
        message.PullToken.ShouldBeNull();
        message.DeliveredAtUtc.ShouldBeNull();
        message.ResourceId.ShouldBe(resourceId);
    }

    [Fact]
    public void EnqueueBatch_Should_GiveAscendingIdsInTheGivenOrder()
    {
        // Arrange
        byte[][] contents = Enumerable.Range(0, 50).Select(i => Encoding.UTF8.GetBytes($"<M{i}/>")).ToArray();

        // Act
        IReadOnlyList<OutboundMessage> messages = OutboundMessage.EnqueueBatch("99999010", contents, UtcNow);

        // Assert
        messages.Select(m => m.Content).ShouldBe(contents);
        messages.Select(m => m.Id).ShouldBe(messages.Select(m => m.Id).Order());
    }
}
