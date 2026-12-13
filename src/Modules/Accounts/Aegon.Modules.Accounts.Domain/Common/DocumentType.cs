namespace Aegon.Modules.Accounts.Domain.Common;

public enum DocumentType
{
    Cpf,
    Cnpj
}

public static class DocumentTypeExtensions
{
    extension(DocumentType type)
    {
        public bool IsCpf => type == DocumentType.Cpf;
        public bool IsCnpj => type == DocumentType.Cnpj;
    }
}