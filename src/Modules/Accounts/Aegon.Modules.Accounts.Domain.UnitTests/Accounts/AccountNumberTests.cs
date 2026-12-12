using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts;

public sealed class AccountNumberTests
{
    #region Create

    [Theory]
    [InlineData(1, "00000001-9")]
    [InlineData(2, "00000002-7")]
    [InlineData(5, "00000005-1")] // remainder 10
    [InlineData(10, "00000010-8")]
    [InlineData(14, "00000014-0")] // remainder 0: digit 11 becomes 0
    [InlineData(99, "00000099-0")] // remainder 1: digit 10 becomes 0
    [InlineData(12345678, "12345678-9")]
    [InlineData(99999999, "99999999-0")]
    public void Create_Should_CalculateCheckDigitAndFormat_WhenNumberIsValid(long number, string expected)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(number);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ToString().ShouldBe(expected);
    }

    [Fact]
    public void Create_Should_KeepNumberAndDigit_WhenNumberIsValid()
    {
        // Act
        AccountNumber accountNumber = AccountNumber.Create(1).Value;

        // Assert
        accountNumber.Number.ShouldBe(1);
        accountNumber.Digit.ShouldBe(9);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNumberIsTheMinimum()
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(AccountNumber.MinNumber);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNumberIsTheMaximum()
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(AccountNumber.MaxNumber);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_000_000)]
    public void Create_Should_ReturnOutOfRangeError_WhenNumberIsOutsideTheRange(long number)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(number);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("AccountNumbers.OutOfRange");
        result.Error.Type.ShouldBe(ErrorType.Failure);
    }

    [Fact]
    public void Create_Should_ReturnEqualAccountNumbers_WhenNumbersAreTheSame()
    {
        // Act
        AccountNumber first = AccountNumber.Create(7).Value;
        AccountNumber second = AccountNumber.Create(7).Value;

        // Assert
        first.ShouldBe(second);
    }

    #endregion
}
