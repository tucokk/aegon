using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts.AccountNumbers;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts.AccountNumbers;

public sealed class AccountNumberTests
{
    private const long MaxSequence = 99_999_999;

    #region Create

    [Theory]
    [InlineData(1, "00000001", 9)]
    [InlineData(5, "00000005", 1)]
    [InlineData(12345678, "12345678", 9)]
    [InlineData(10000000, "10000000", 2)]
    public void Create_Should_PadSequenceAndCalculateDigit_WhenSequenceIsInRange(
        long sequence,
        string expectedSequence,
        int expectedDigit)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(sequence);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Sequence.ShouldBe(expectedSequence);
        result.Value.Digit.ShouldBe(expectedDigit);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenSequenceIsMaxValue()
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(MaxSequence);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Sequence.ShouldBe("99999999");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(MaxSequence + 1)]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    public void Create_Should_ReturnSequenceOutOfRange_WhenSequenceIsOutOfRange(long sequence)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(sequence);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountNumberErrors.SequenceOutOfRange(MaxSequence));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(1234)]
    [InlineData(87654321)]
    [InlineData(MaxSequence)]
    public void Create_Should_ProduceNumberThatPassesParse_WhenSequenceIsInRange(long sequence)
    {
        // Arrange
        AccountNumber created = AccountNumber.Create(sequence).Value;

        // Act
        Result<AccountNumber> parsed = AccountNumber.Parse(created.Sequence, created.Digit);

        // Assert
        parsed.IsSuccess.ShouldBeTrue();
        parsed.Value.ShouldBe(created);
    }

    [Theory]
    [InlineData(6)]  // weighted sum 12, remainder 1 -> 11 - 1 = 10 -> digit 0
    [InlineData(14)] // weighted sum 11, remainder 0 -> 11 - 0 = 11 -> digit 0
    public void Create_Should_ReturnDigitZero_WhenModulusGivesTenOrEleven(long sequence)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Create(sequence);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Digit.ShouldBe(0);
    }

    #endregion

    #region Parse

    [Theory]
    [InlineData("00000001", 9)]
    [InlineData("12345678", 9)]
    [InlineData("00000000", 0)]
    [InlineData("10000000", 2)]
    public void Parse_Should_ReturnSuccess_WhenSequenceAndDigitAreValid(string sequence, int digit)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse(sequence, digit);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Sequence.ShouldBe(sequence);
        result.Value.Digit.ShouldBe(digit);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("ABCDEFGH")]
    [InlineData("1234567A")]
    [InlineData("1234 678")]
    [InlineData("-1234567")]
    [InlineData("１２３４５６７８")]
    public void Parse_Should_ReturnInvalidSequence_WhenSequenceIsNotEightDigits(string sequence)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse(sequence, 0);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountNumberErrors.InvalidSequence(8));
    }

    [Theory]
    [InlineData("00000001", 0)]
    [InlineData("00000001", 8)]
    [InlineData("12345678", 0)]
    [InlineData("00000000", 1)]
    [InlineData("10000000", 9)]
    public void Parse_Should_ReturnInvalidCheckDigit_WhenDigitDoesNotMatch(string sequence, int digit)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse(sequence, digit);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountNumberErrors.InvalidCheckDigit);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(99)]
    public void Parse_Should_ReturnInvalidCheckDigit_WhenDigitIsOutOfRange(int digit)
    {
        // Act
        Result<AccountNumber> result = AccountNumber.Parse("00000001", digit);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountNumberErrors.InvalidCheckDigit);
    }

    #endregion

    [Fact]
    public void Equals_Should_BeTrue_WhenSequenceAndDigitAreEqual()
    {
        AccountNumber.Create(1).Value.ShouldBe(AccountNumber.Parse("00000001", 9).Value);
    }
}
