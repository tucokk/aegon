using System.Reflection;
using Aegon.ArchitectureTests.Abstractions;
using Aegon.Modules.Accounts.Infrastructure;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Infrastructure;
using FluentAssertions;

namespace Aegon.ArchitectureTests.Layers;

public class ModuleTests : BaseTest
{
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
