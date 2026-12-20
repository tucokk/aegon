using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Domain.Messages;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class ResourceIdTests
{
    [Fact]
    public void New_Should_HaveThirtyTwoBase64CharactersOfTwentyFourBytes()
    {
        // Act
        ResourceId resourceId = ResourceId.New();

        // Assert
        resourceId.Value.Length.ShouldBe(ResourceId.Length);
        Convert.FromBase64String(resourceId.Value).Length.ShouldBe(24);
    }

    [Fact]
    public void New_Should_BeDifferentEachTime()
    {
        // Act
        ResourceId first = ResourceId.New();
        ResourceId second = ResourceId.New();

        // Assert
        first.ShouldNotBe(second);
    }

    [Fact]
    public void Create_Should_AcceptTheManualExample()
    {
        // Act
        Result<ResourceId> result = ResourceId.Create("UEkBbgR78VqKK/uvuq9O0r9bqXyBH9Ur");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("UEkBbgR78VqKK/uvuq9O0r9bqXyBH9Ur");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UEkBbgR78VqKK/uvuq9O0r9bqXyBH9U")]
    [InlineData("UEkBbgR78VqKK/uvuq9O0r9bqXyBH9Ur=")]
    [InlineData("UEkBbgR78VqKK/uvuq9O0r9bqXyBH9U!")]
    public void Create_Should_Fail_WhenNotThirtyTwoBase64Characters(string? value)
    {
        // Act
        Result<ResourceId> result = ResourceId.Create(value);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ResourceIdErrors.InvalidFormat);
    }
}
