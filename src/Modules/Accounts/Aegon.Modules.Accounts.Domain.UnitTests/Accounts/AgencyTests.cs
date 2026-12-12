using Aegon.Modules.Accounts.Domain.Accounts;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts;

public sealed class AgencyTests
{
    [Fact]
    public void Default_Should_BeAgency0001()
    {
        // Act & Assert
        Agency.Default.Value.ShouldBe("0001");
    }

    [Fact]
    public void Default_Should_BeEqualEveryTime()
    {
        // Act & Assert
        Agency.Default.ShouldBe(Agency.Default);
    }
}
