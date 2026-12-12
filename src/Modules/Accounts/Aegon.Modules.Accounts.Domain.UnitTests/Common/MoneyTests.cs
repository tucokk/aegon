using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Common;

public sealed class MoneyTests
{
    // decimal is not a valid attribute argument, so the amounts come from TheoryData.
    public static TheoryData<decimal> AmountsWithUpToTwoDecimalPlaces => new()
    {
        0m,
        10m,
        10.5m,
        10.55m,
        0.01m,
        9_999_999_999_999_999.99m
    };

    public static TheoryData<decimal> NegativeAmounts => new()
    {
        -0.01m,
        -3.20m,
        -1_000m
    };

    public static TheoryData<decimal> AmountsWithMoreThanTwoDecimalPlaces => new()
    {
        10.555m,
        0.001m,
        -0.001m,
        1.234m
    };

    #region Zero

    [Fact]
    public void Zero_Should_HaveAmountZero()
    {
        // Act & Assert
        Money.Zero.Amount.ShouldBe(0m);
    }

    [Fact]
    public void Zero_Should_BeEqualEveryTime()
    {
        // Act & Assert
        Money.Zero.ShouldBe(Money.Zero);
    }

    #endregion

    #region Create

    [Theory]
    [MemberData(nameof(AmountsWithUpToTwoDecimalPlaces))]
    public void Create_Should_ReturnMoney_WhenAmountHasUpToTwoDecimalPlaces(decimal amount)
    {
        // Act
        Result<Money> result = Money.Create(amount);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(amount);
    }

    [Theory]
    [MemberData(nameof(AmountsWithMoreThanTwoDecimalPlaces))]
    public void Create_Should_ReturnTooManyDecimalPlacesError_WhenAmountHasMoreThanTwoDecimalPlaces(decimal amount)
    {
        // Act
        Result<Money> result = Money.Create(amount);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Money.TooManyDecimalPlaces");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Theory]
    [MemberData(nameof(NegativeAmounts))]
    public void Create_Should_ReturnNegativeError_WhenAmountIsNegative(decimal amount)
    {
        // Act
        Result<Money> result = Money.Create(amount);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Money.Negative");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnMoney_WhenAmountHasTrailingZerosBeyondTwoDecimalPlaces()
    {
        // Arrange: 1.500m has scale 3, but the value is exactly 1.50
        const decimal amount = 1.500m;

        // Act
        Result<Money> result = Money.Create(amount);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(1.50m);
    }

    #endregion

    #region Equality

    [Fact]
    public void Equals_Should_BeTrue_WhenAmountsAreEqual()
    {
        // Arrange
        Money first = Money.Create(10.50m).Value;
        Money second = Money.Create(10.50m).Value;

        // Act & Assert
        first.ShouldBe(second);
        first.GetHashCode().ShouldBe(second.GetHashCode());
    }

    [Fact]
    public void Equals_Should_IgnoreTrailingZeros()
    {
        // Arrange
        Money withoutScale = Money.Create(1m).Value;
        Money withScale = Money.Create(1.00m).Value;

        // Act & Assert
        withoutScale.ShouldBe(withScale);
    }

    [Fact]
    public void Equals_Should_BeFalse_WhenAmountsAreDifferent()
    {
        // Arrange
        Money first = Money.Create(10.50m).Value;
        Money second = Money.Create(10.51m).Value;

        // Act & Assert
        first.ShouldNotBe(second);
    }

    [Fact]
    public void Equals_Should_MatchZero_WhenAmountIsZero()
    {
        // Act & Assert
        Money.Create(0m).Value.ShouldBe(Money.Zero);
    }

    #endregion

    #region IsZero

    public static TheoryData<decimal, bool> AmountsAndTheirZeroness => new()
    {
        { 0m, true },
        { 0.00m, true },
        { 0.01m, false },
        { 500m, false }
    };

    [Theory]
    [MemberData(nameof(AmountsAndTheirZeroness))]
    public void IsZero_Should_BeTrue_OnlyWhenAmountIsZero(decimal amount, bool expected)
    {
        // Arrange
        Money money = Money.Create(amount).Value;

        // Act & Assert
        money.IsZero.ShouldBe(expected);
    }

    [Fact]
    public void IsZero_Should_BeTrue_ForMoneyZero()
    {
        // Act & Assert
        Money.Zero.IsZero.ShouldBeTrue();
    }

    #endregion

    #region Add

    [Fact]
    public void Add_Should_ReturnTheSum()
    {
        // Arrange
        Money left = Money.Create(100.00m).Value;
        Money right = Money.Create(30.50m).Value;

        // Act
        Money result = left + right;

        // Assert
        result.Amount.ShouldBe(130.50m);
    }

    [Fact]
    public void Add_Should_ReturnTheOtherOperand_WhenOneIsZero()
    {
        // Arrange
        Money amount = Money.Create(25.75m).Value;

        // Act & Assert
        (Money.Zero + amount).ShouldBe(amount);
        (amount + Money.Zero).ShouldBe(amount);
    }

    [Fact]
    public void Add_Should_NotChangeTheOperands()
    {
        // Arrange
        Money left = Money.Create(100m).Value;
        Money right = Money.Create(40m).Value;

        // Act
        _ = left + right;

        // Assert
        left.Amount.ShouldBe(100m);
        right.Amount.ShouldBe(40m);
    }

    #endregion

    #region Subtract

    [Fact]
    public void Subtract_Should_ReturnTheDifference()
    {
        // Arrange
        Money balance = Money.Create(100.00m).Value;
        Money reserved = Money.Create(30.50m).Value;

        // Act
        Money available = balance - reserved;

        // Assert
        available.Amount.ShouldBe(69.50m);
    }

    [Fact]
    public void Subtract_Should_ReturnZero_WhenAmountsAreEqual()
    {
        // Arrange
        Money amount = Money.Create(25.75m).Value;

        // Act
        Money result = amount - amount;

        // Assert
        result.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Subtract_Should_Throw_WhenRightIsGreater()
    {
        // Arrange
        Money left = Money.Create(10m).Value;
        Money right = Money.Create(15.25m).Value;

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => left - right);
    }

    [Fact]
    public void Subtract_Should_NotChangeTheOperands()
    {
        // Arrange
        Money left = Money.Create(100m).Value;
        Money right = Money.Create(40m).Value;

        // Act
        _ = left - right;

        // Assert
        left.Amount.ShouldBe(100m);
        right.Amount.ShouldBe(40m);
    }

    #endregion

    #region ToString

    public static TheoryData<decimal, string> AmountsAndTheirText => new()
    {
        { 0m, "0.00" },
        { 10m, "10.00" },
        { 10.5m, "10.50" },
        { 1234.56m, "1234.56" }
    };

    [Theory]
    [MemberData(nameof(AmountsAndTheirText))]
    public void ToString_Should_FormatWithTwoDecimalPlaces(decimal amount, string expected)
    {
        // Arrange
        Money money = Money.Create(amount).Value;

        // Act & Assert
        money.ToString().ShouldBe(expected);
    }

    #endregion
}
