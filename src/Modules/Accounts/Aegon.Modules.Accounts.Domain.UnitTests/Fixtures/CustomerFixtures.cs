using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;

internal static class CustomerFixtures
{
    internal const string DefaultCpf = "11144477735";
    internal const string DefaultCnpj = "11222333000181";
    internal const string DefaultName = "Maria Souza";
    internal const string DefaultCompanyName = "Padaria Pão Quente Ltda";
    internal static readonly DateTime DefaultUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    internal static Document CreateDocument(string value = DefaultCpf) => Document.Create(value).Value;

    internal static Result<Customer> CreateCustomerResult(
        string name = DefaultName,
        string document = DefaultCpf,
        DateTime? utcNow = null,
        string? tradeName = null) => Customer.Create(
            CreateDocument(document),
            name,
            tradeName,
            utcNow ?? DefaultUtcNow);

    internal static Customer CreateCustomer(
        string name = DefaultName,
        string document = DefaultCpf,
        DateTime? utcNow = null,
        string? tradeName = null) => CreateCustomerResult(name, document, utcNow, tradeName).Value;
}
