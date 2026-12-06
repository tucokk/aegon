using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;

internal static class CustomerFixtures
{
    internal const string ValidCpf = "52998224725";
    internal const string ValidCnpj = "11222333000181";
    internal const string DefaultName = "Maria da Silva";
    internal const string DefaultTradingName = "Padaria da Maria";
    
    internal static readonly DateTime DefaultUtcNow = 
        new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    internal static readonly Address DefaultAddress = 
        Address.Create("01310100", "SP", "São Paulo", "Avenida Paulista, 1000").Value;

    internal static Document Cpf() => 
        Document.Create(ValidCpf).Value;

    internal static Document Cnpj() => 
        Document.Create(ValidCnpj).Value;

    internal static Result<Customer> CreatePersonResult(
        string name = DefaultName,
        string? tradingName = null,
        DateTime? utcNow = null) => 
        Customer.Create(name, tradingName, Cpf(), DefaultAddress, utcNow ?? DefaultUtcNow);

    internal static Result<Customer> CreateBusinessResult(
        string name = "Padaria da Maria LTDA",
        string? tradingName = DefaultTradingName,
        DateTime? utcNow = null) =>
        Customer.Create(name, tradingName, Cnpj(), DefaultAddress, utcNow ?? DefaultUtcNow);

    internal static Customer CreatePerson() => CreatePersonResult().Value;

    internal static Customer CreateBusiness() => CreateBusinessResult().Value;
}
