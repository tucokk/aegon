using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.PiAccounts;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class PiAccountTests
{
    private static readonly DateTime UtcNow = new(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Open_Should_StartWithTheInitialBalance()
    {
        // Act
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 1000m, active: true, UtcNow);

        // Assert
        account.Ispb.Value.ShouldBe("99999010");
        account.Balance.ShouldBe(1000m);
        account.BlockedAmount.ShouldBe(0m);
        account.AvailableBalance.ShouldBe(1000m);
        account.IsActive.ShouldBeTrue();
        account.OpenedAtUtc.ShouldBe(UtcNow);
    }

    [Fact]
    public void Open_Should_LeaveTheAccountInactive_WhenAsked()
    {
        // Act
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 0m, active: false, UtcNow);

        // Assert
        account.Status.ShouldBe(PiAccountStatus.Inactive);
        account.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Deposit_Should_IncreaseTheBalance()
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 100m, active: true, UtcNow);

        // Act
        var result = account.Deposit(50m);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(150m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Deposit_Should_Fail_WhenTheAmountIsNotPositive(decimal amount)
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 100m, active: true, UtcNow);

        // Act
        var result = account.Deposit(amount);

        // Assert
        result.Error.ShouldBe(PiAccountErrors.AmountMustBePositive);
        account.Balance.ShouldBe(100m);
    }

    [Fact]
    public void Block_Should_ReduceTheAvailableBalanceOnly()
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 100m, active: true, UtcNow);

        // Act
        var result = account.Block(60m);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(100m);
        account.BlockedAmount.ShouldBe(60m);
        account.AvailableBalance.ShouldBe(40m);
    }

    [Fact]
    public void Block_Should_Fail_WhenTheAvailableBalanceDoesNotCoverTheAmount()
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 100m, active: true, UtcNow);
        account.Block(60m);

        // Act
        var result = account.Block(50m);

        // Assert
        result.Error.ShouldBe(PiAccountErrors.InsufficientFunds);
        account.BlockedAmount.ShouldBe(60m);
    }

    [Fact]
    public void Release_Should_GiveTheBlockedAmountBack()
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 100m, active: true, UtcNow);
        account.Block(60m);

        // Act
        account.Release(60m);

        // Assert
        account.BlockedAmount.ShouldBe(0m);
        account.Balance.ShouldBe(100m);
    }

    [Fact]
    public void Debit_Should_TakeTheBlockedAmountFromTheBalance()
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999010").Value, 100m, active: true, UtcNow);
        account.Block(60m);

        // Act
        account.Debit(60m);

        // Assert
        account.Balance.ShouldBe(40m);
        account.BlockedAmount.ShouldBe(0m);
    }

    [Fact]
    public void Credit_Should_IncreaseTheBalance()
    {
        // Arrange
        var account = PiAccount.Open(Ispb.Create("99999020").Value, 100m, active: true, UtcNow);

        // Act
        account.Credit(60m);

        // Assert
        account.Balance.ShouldBe(160m);
    }
}
