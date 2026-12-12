using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Common;

public sealed class DocumentTests
{
    #region Create

    [Theory]
    [InlineData("11144477735")]
    [InlineData("52998224725")]
    [InlineData("12345678909")]
    public void Create_Should_ReturnSuccess_WhenCpfIsValid(string cpf)
    {
        // Act
        Result<Document> result = Document.Create(cpf);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(cpf);
    }

    [Theory]
    [InlineData("11144477736")] // second check digit is wrong
    [InlineData("11144477725")] // first check digit is wrong
    [InlineData("1114447773")] // 10 digits
    [InlineData("111444777350")] // 12 digits
    [InlineData("11111111111")] // repeated digits
    [InlineData("00000000000")] // repeated digits
    [InlineData("111.444.777-35")] // mask
    [InlineData("1114447773A")] // letter
    [InlineData("11144477 35")] // space
    [InlineData("١١١٤٤٤٧٧٧٣٥")] // non-ASCII digits
    [InlineData("")]
    public void Create_Should_ReturnInvalidFormatError_WhenCpfIsInvalid(string cpf)
    {
        // Act
        Result<Document> result = Document.Create(cpf);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Documents.InvalidFormat");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnEqualDocuments_WhenValuesAreTheSame()
    {
        // Act
        Document first = Document.Create("11144477735").Value;
        Document second = Document.Create("11144477735").Value;

        // Assert
        first.ShouldBe(second);
    }

    #endregion

    #region IsValid

    [Theory]
    [InlineData("11144477735", true)]
    [InlineData("11144477736", false)]
    [InlineData("11111111111", false)]
    [InlineData("1114447773", false)]
    public void IsValid_Should_ReflectCpfValidity(string value, bool expected)
    {
        // Act & Assert
        Document.IsValid(value).ShouldBe(expected);
    }

    #endregion

    #region ToString

    [Fact]
    public void ToString_Should_ReturnTheDocumentValue()
    {
        // Arrange
        Document document = Document.Create("11144477735").Value;

        // Act & Assert
        document.ToString().ShouldBe("11144477735");
    }

    #endregion
}
