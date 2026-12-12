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

    #region Parse

    [Theory]
    [InlineData("00000001-9", 1, 9)]
    [InlineData("00000002-7", 2, 7)]
    [InlineData("00000005-1", 5, 1)]
    [InlineData("00000014-0", 14, 0)]
    [InlineData("00000099-0", 99, 0)]
    [InlineData("12345678-9", 12345678, 9)]
    [InlineData("99999999-0", 99999999, 0)]
    public void Parse_Should_ReturnAccountNumber_WhenTextIsValid(string text, long expectedNumber, int expectedDigit)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse(text);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Number.ShouldBe(expectedNumber);
        result.Value.Digit.ShouldBe(expectedDigit);
        result.Value.ToString().ShouldBe(text);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("1")] // too short
    [InlineData("000000019")] // no hyphen
    [InlineData("00000001-")] // no check digit
    [InlineData("0000001-9")] // 7 digits
    [InlineData("000000001-9")] // 9 digits
    [InlineData("00000001-99")] // 2 check digits
    [InlineData("0000000a-9")] // letter in the number
    [InlineData("00000001-a")] // letter in the check digit
    [InlineData("00000001_9")] // wrong separator
    [InlineData("00000001 9")] // space as separator
    [InlineData(" 0000001-9")] // leading space
    [InlineData("00000001-9 ")] // trailing space
    [InlineData("-0000001-9")] // sign
    [InlineData("٠٠٠٠٠٠٠١-٩")] // non-ASCII digits
    [InlineData("00000000-0")] // number below the minimum
    public void Parse_Should_ReturnInvalidFormatError_WhenTextIsMalformed(string? text)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse(text);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("AccountNumbers.InvalidFormat");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Theory]
    [InlineData("00000001-8")]
    [InlineData("00000001-0")]
    [InlineData("00000002-0")]
    [InlineData("00000099-1")]
    [InlineData("99999999-9")]
    public void Parse_Should_ReturnInvalidCheckDigitError_WhenDigitDoesNotMatch(string text)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse(text);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("AccountNumbers.InvalidCheckDigit");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Parse_Should_RejectEveryDigitExceptTheCalculatedOne()
    {
        // Arrange: the check digit of 00000001 is 9
        const int calculatedDigit = 9;

        for (var digit = 0; digit <= 9; digit++)
        {
            // Act
            Result<AccountNumber> result = AccountNumber.Parse($"00000001-{digit}");

            // Assert
            result.IsSuccess.ShouldBe(digit == calculatedDigit, $"digit {digit}");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(1_234_567)]
    [InlineData(99_999_999)]
    public void Parse_Should_ReturnTheSameAccountNumber_WhenGivenTheTextOfCreate(long number)
    {
        // Arrange
        AccountNumber created = AccountNumber.Create(number).Value;

        // Act
        Result<AccountNumber> result = AccountNumber.Parse(created.ToString());

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(created);
    }

    #endregion
}
