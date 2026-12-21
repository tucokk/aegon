using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Features.Messages.ReceiveMessages;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Aegon.Modules.Bacen.UnitTests.Features.Messages;

public sealed class ReceiveMessagesTests
{
    public sealed class Handler
    {
        private static readonly DateTime UtcNow = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

        [Fact]
        public async Task Handle_Should_StoreEachMessageAndReturnTheirResourceIds()
        {
            // Arrange
            await using BacenDbContext dbContext = CreateDbContext();
            ReceiveMessages.Handler handler = CreateHandler(dbContext);
            byte[][] contents = ["<A/>"u8.ToArray(), "<B/>"u8.ToArray()];

            // Act
            Result<string[]> result = await handler.Handle(
                new ReceiveMessages.Command("99999010", contents),
                CancellationToken.None);

            // Assert
            result.IsSuccess.ShouldBeTrue();
            result.Value.Length.ShouldBe(2);
            result.Value.Distinct().Count().ShouldBe(2);

            List<InboundMessage> stored = await dbContext.InboundMessages.ToListAsync();
            stored.Select(m => m.ResourceId.Value).ShouldBe(result.Value, ignoreOrder: true);
            stored.ShouldAllBe(m => m.Ispb.Value == "99999010" && m.ReceivedAtUtc == UtcNow);
            stored.Select(m => m.Content).ShouldBe(contents, ignoreOrder: true);
        }

        private static BacenDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<BacenDbContext>()
                .UseInMemoryDatabase($"bacen-{Guid.NewGuid()}")
                .Options);

        private static ReceiveMessages.Handler CreateHandler(BacenDbContext dbContext)
        {
            IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
            dateTimeProvider.UtcNow.Returns(UtcNow);

            return new ReceiveMessages.Handler(
                dateTimeProvider,
                dbContext,
                NullLogger<ReceiveMessages.Handler>.Instance);
        }
    }

    public sealed class Validator
    {
        private readonly ReceiveMessages.Validator _validator = new();

        [Fact]
        public void Validate_Should_RejectMoreMessagesThanTheLimit()
        {
            // Arrange
            byte[][] contents = Enumerable.Range(0, InboundMessage.MaxPerRequest + 1).Select(_ => "<A/>"u8.ToArray()).ToArray();

            // Act
            ValidationResult result = _validator.Validate(new ReceiveMessages.Command("99999010", contents));

            // Assert
            result.Errors.Select(e => e.ErrorCode).ShouldContain(InboundMessageErrors.TooManyMessages.Code);
        }

        [Theory]
        [InlineData("9999901")]
        [InlineData("9999901A")]
        public void Validate_Should_RejectInvalidIspb(string ispb)
        {
            // Act
            ValidationResult result = _validator.Validate(new ReceiveMessages.Command(ispb, ["<A/>"u8.ToArray()]));

            // Assert
            result.Errors.Select(e => e.ErrorCode).ShouldContain(IspbErrors.InvalidFormat.Code);
        }

        [Fact]
        public void Validate_Should_RejectEmptyMessages()
        {
            // Act
            ValidationResult result = _validator.Validate(new ReceiveMessages.Command("99999010", [[]]));

            // Assert
            result.Errors.Select(e => e.ErrorCode).ShouldContain(InboundMessageErrors.ContentRequired.Code);
        }
    }
}
