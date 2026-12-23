using System.Reflection;
using Aegon.ArchitectureTests.Abstractions;
using Aegon.Modules.Accounts.Infrastructure;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Infrastructure;
using Aegon.Modules.Spi.Infrastructure;
using FluentAssertions;

namespace Aegon.ArchitectureTests.Layers;

public class ModuleTests : BaseTest
{
    private static readonly List<Assembly> SpiAssemblies =
    [
        Modules.Spi.Domain.AssemblyReference.Assembly,
        Modules.Spi.Application.AssemblyReference.Assembly,
        Modules.Spi.Presentation.AssemblyReference.Assembly,
        typeof(SpiModule).Assembly
    ];

    [Fact]
    public void ExampleModule_ShouldNotReferenceAnyOtherModule()
    {
        List<Assembly> exampleAssemblies =
        [
            typeof(Item).Assembly,
            Modules.Example.Application.AssemblyReference.Assembly,
            Modules.Example.Presentation.AssemblyReference.Assembly,
            typeof(ExampleModule).Assembly
        ];

        GetForbiddenModuleReferences(exampleAssemblies, "Example").Should().BeEmpty();
    }

    [Fact]
    public void AccountsModule_ShouldNotReferenceAnyOtherModule()
    {
        List<Assembly> accountsAssemblies =
        [
            Modules.Accounts.Domain.AssemblyReference.Assembly,
            Modules.Accounts.Application.AssemblyReference.Assembly,
            Modules.Accounts.Presentation.AssemblyReference.Assembly,
            typeof(AccountsModule).Assembly
        ];

        GetForbiddenModuleReferences(accountsAssemblies, "Accounts").Should().BeEmpty();
    }

    [Fact]
    public void BacenModule_ShouldNotReferenceAnyOtherModule()
    {
        GetForbiddenModuleReferences([Modules.Bacen.AssemblyReference.Assembly], "Bacen").Should().BeEmpty();
    }

    [Fact]
    public void SpiModule_ShouldNotReferenceAnyOtherModule()
    {
        GetForbiddenModuleReferences(SpiAssemblies, "Spi").Should().BeEmpty();
    }

    // The Spi talks to the simulated BCB only over HTTP, as it would with the real one
    // (docs/decisions/bacen-simulation.md): no reference in either direction, not even PublicApi.
    [Fact]
    public void SpiModule_ShouldNotReferenceBacenModule()
    {
        SpiAssemblies
            .SelectMany(assembly => assembly.GetReferencedAssemblies())
            .Select(reference => reference.Name)
            .Should().NotContain(name => name!.StartsWith("Aegon.Modules.Bacen", StringComparison.Ordinal));
    }

    [Fact]
    public void BacenModule_ShouldNotReferenceSpiModule()
    {
        Modules.Bacen.AssemblyReference.Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Should().NotContain(name => name!.StartsWith("Aegon.Modules.Spi", StringComparison.Ordinal));
    }

    [Fact]
    public void Module_ShouldAllowReferencingOtherModulePublicApi()
    {
        GetForbiddenModuleReferences(["Aegon.Modules.Accounts.PublicApi"], "Spi").Should().BeEmpty();
    }

    [Theory]
    [InlineData("Aegon.Modules.Accounts.Application")]
    [InlineData("Aegon.Modules.Accounts.Domain")]
    [InlineData("Aegon.Modules.Accounts.Infrastructure")]
    [InlineData("Aegon.Modules.Accounts.Presentation")]
    [InlineData("Aegon.Modules.Accounts.IntegrationEvents")]
    public void SpiModule_ShouldNotReferenceOtherModuleLayers(string reference)
    {
        GetForbiddenModuleReferences([reference], "Spi").Should().Contain(reference);
    }

    [Fact]
    public void SpiAssemblyReferencingAccountsApplication_ShouldBeDetected()
    {
        List<Assembly> accountsAssemblies =
        [
            Modules.Accounts.Presentation.AssemblyReference.Assembly,
            typeof(AccountsModule).Assembly
        ];

        GetForbiddenModuleReferences(accountsAssemblies, "Spi")
            .Should().Contain("Aegon.Modules.Accounts.Application");
    }
}
