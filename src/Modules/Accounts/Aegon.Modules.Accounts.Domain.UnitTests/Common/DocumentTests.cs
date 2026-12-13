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

    [Theory]
    [InlineData("11222333000181")]
    [InlineData("11444777000161")]
    [InlineData("12ABC34501DE35")] // alphanumeric
    [InlineData("11222330000903")] // first check digit is 0 (remainder below 2)
    [InlineData("11222330000490")] // second check digit is 0 (remainder below 2)
    [InlineData("11222330000300")] // both check digits are 0
    public void Create_Should_ReturnSuccess_WhenCnpjIsValid(string cnpj)
    {
        // Act
        Result<Document> result = Document.Create(cnpj);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(cnpj);
    }

    [Theory]
    [InlineData("11222333000182")] // second check digit is wrong
    [InlineData("11222333000191")] // first check digit is wrong
    [InlineData("1122233300018")] // 13 characters
    [InlineData("112223330001810")] // 15 characters
    [InlineData("12abc34501de35")] // lowercase letters
    [InlineData("12ABC34501DE3A")] // letter in the check digits
    [InlineData("11111111111111")] // repeated digits
    [InlineData("00000000000000")] // repeated digits
    [InlineData("11.222.333/0001-81")] // mask
    [InlineData("12ABC34501 E35")] // space
    [InlineData("١١٢٢٢٣٣٣٠٠٠١٨١")] // non-ASCII digits
    public void Create_Should_ReturnInvalidFormatError_WhenCnpjIsInvalid(string cnpj)
    {
        // Act
        Result<Document> result = Document.Create(cnpj);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Documents.InvalidFormat");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Theory]
    [InlineData("11144477735", DocumentType.Cpf)]
    [InlineData("11222333000181", DocumentType.Cnpj)]
    [InlineData("12ABC34501DE35", DocumentType.Cnpj)]
    public void Create_Should_SetTheDocumentTypeFromTheValue(string value, DocumentType expected)
    {
        // Act
        Document document = Document.Create(value).Value;

        // Assert
        document.Type.ShouldBe(expected);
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
    [InlineData("11222333000181", true)]
    [InlineData("12ABC34501DE35", true)]
    [InlineData("11222333000182", false)]
    [InlineData("12abc34501de35", false)]
    public void IsValid_Should_ReflectDocumentValidity(string value, bool expected)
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
