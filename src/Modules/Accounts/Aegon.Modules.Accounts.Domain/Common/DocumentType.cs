namespace Aegon.Modules.Accounts.Domain.Common;

public enum DocumentType
{
    CPF,
    CNPJ
}

public static class DocumentTypeExtensions
{
    extension(DocumentType type)
    {
        public bool IsCpf => type == DocumentType.CPF;
        public bool IsCnpj => type == DocumentType.CNPJ;
    }
}