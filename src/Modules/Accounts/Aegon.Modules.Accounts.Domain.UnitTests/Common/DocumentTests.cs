using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Common;

public sealed class DocumentTests
{
    private const string ValidCpf = "52998224725";
    private const string ValidCnpj = "11222333000181";
    private const string ValidAlphanumericCnpj = "12ABC34501DE35";

    #region Create

    [Fact]
    public void Create_Should_ReturnCpf_WhenValueIsValidCpf()
    {
        // Act
        Result<Document> result = Document.Create(ValidCpf);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(ValidCpf);
        result.Value.Type.ShouldBe(DocumentType.CPF);
    }

    [Theory]
    [InlineData(ValidCnpj)]
    [InlineData(ValidAlphanumericCnpj)]
    public void Create_Should_ReturnCnpj_WhenValueIsValidCnpj(string value)
    {
        // Act
        Result<Document> result = Document.Create(value);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(value);
        result.Value.Type.ShouldBe(DocumentType.CNPJ);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("5299822472")]
    [InlineData("529982247251")]
    [InlineData("1122233300018")]
    [InlineData("112223330001811")]
    [InlineData("52998224726")]
    [InlineData("52998224735")]
    [InlineData("11222333000182")]
    [InlineData("11222333000191")]
    [InlineData("12ABC34501DE36")]
    [InlineData("11111111111")]
    [InlineData("00000000000")]
    [InlineData("11111111111111")]
    [InlineData("00000000000000")]
    [InlineData("529.982.247-25")]
    [InlineData("11.222.333/0001-81")]
    [InlineData("5299822472A")]
    [InlineData("12abc34501de35")]
    [InlineData("12ABC34501DEAB")]
    public void Create_Should_ReturnInvalidFormat_WhenValueIsNotAValidCpfOrCnpj(string value)
    {
        // Act
        Result<Document> result = Document.Create(value);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(DocumentErrors.InvalidFormat);
    }

    #endregion

    #region IsValid / IsCpf / IsCnpj

    [Theory]
    [InlineData(ValidCpf, true, true, false)]
    [InlineData(ValidCnpj, true, false, true)]
    [InlineData(ValidAlphanumericCnpj, true, false, true)]
    [InlineData("52998224726", false, false, false)]
    [InlineData("11222333000182", false, false, false)]
    [InlineData("", false, false, false)]
    public void Validators_Should_ClassifyValue(string value, bool isValid, bool isCpf, bool isCnpj)
    {
        // Assert
        Document.IsValid(value).ShouldBe(isValid);
        Document.IsCpf(value).ShouldBe(isCpf);
        Document.IsCnpj(value).ShouldBe(isCnpj);
    }

    #endregion

    #region DocumentType

    [Fact]
    public void DocumentType_Should_ExposeIsCpfAndIsCnpj()
    {
        // Assert
        DocumentType.CPF.IsCpf.ShouldBeTrue();
        DocumentType.CPF.IsCnpj.ShouldBeFalse();
        DocumentType.CNPJ.IsCnpj.ShouldBeTrue();
        DocumentType.CNPJ.IsCpf.ShouldBeFalse();
    }

    #endregion
}
