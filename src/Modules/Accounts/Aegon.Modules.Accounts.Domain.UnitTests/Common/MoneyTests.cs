using System.Globalization;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Common;

public sealed class MoneyTests
{
    #region Create

    [Theory]
    [InlineData("0")]
    [InlineData("0.01")]
    [InlineData("1500.50")]
    public void Create_Should_ReturnSuccess_WhenAmountIsValid(string amount)
    {
        // Act
        Result<Money> result = Money.Create(decimal.Parse(amount, CultureInfo.InvariantCulture), Currency.Brl);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(decimal.Parse(amount, CultureInfo.InvariantCulture));
        result.Value.Currency.ShouldBe(Currency.Brl);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("-100")]
    public void Create_Should_ReturnNegativeAmount_WhenAmountIsNegative(string amount)
    {
        // Act
        Result<Money> result = Money.Create(decimal.Parse(amount, CultureInfo.InvariantCulture), Currency.Brl);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(MoneyErrors.NegativeAmount);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("10.123")]
    public void Create_Should_ReturnInvalidScale_WhenAmountHasMoreThanTwoDecimalPlaces(string amount)
    {
        // Act
        Result<Money> result = Money.Create(decimal.Parse(amount, CultureInfo.InvariantCulture), Currency.Brl);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(MoneyErrors.InvalidScale);
    }

    #endregion

    #region Zero

    [Fact]
    public void Zero_Should_ReturnZeroAmount_InGivenCurrency()
    {
        // Act
        Money zero = Money.Zero(Currency.Brl);

        // Assert
        zero.Amount.ShouldBe(0m);
        zero.Currency.ShouldBe(Currency.Brl);
    }

    #endregion

    #region Sum

    [Fact]
    public void Sum_Should_ReturnSum_WhenAddingTwoAmounts()
    {
        // Arrange
        Money first = Money.Create(100.25m, Currency.Brl).Value;
        Money second = Money.Create(50m, Currency.Brl).Value;

        // Act
        Result<Money> result = first.Sum(second);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(150.25m);
        result.Value.Currency.ShouldBe(Currency.Brl);
    }

    #endregion

    #region Subtract

    [Fact]
    public void Subtract_Should_ReturnDifference_WhenAmountIsLessThanBalance()
    {
        // Arrange
        Money balance = Money.Create(100m, Currency.Brl).Value;
        Money amount = Money.Create(30.5m, Currency.Brl).Value;

        // Act
        Result<Money> result = balance.Subtract(amount);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(69.5m);
    }

    [Fact]
    public void Subtract_Should_ReturnZero_WhenAmountEqualsBalance()
    {
        // Arrange
        Money balance = Money.Create(100m, Currency.Brl).Value;

        // Act
        Result<Money> result = balance.Subtract(balance);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(0m);
    }

    [Fact]
    public void Subtract_Should_ReturnNegativeAmount_WhenAmountIsGreaterThanBalance()
    {
        // Arrange
        Money balance = Money.Create(100m, Currency.Brl).Value;
        Money amount = Money.Create(100.01m, Currency.Brl).Value;

        // Act
        Result<Money> result = balance.Subtract(amount);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(MoneyErrors.NegativeAmount);
    }

    #endregion
}
