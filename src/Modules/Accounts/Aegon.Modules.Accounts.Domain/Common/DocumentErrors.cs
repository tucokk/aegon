using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public static class DocumentErrors
{
    public static Error InvalidFormat => Error.Validation(
        "Documents.InvalidFormat", 
        $"The document provided is not a valid CPF or CNPJ.");
}