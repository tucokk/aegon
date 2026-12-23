using System.Reflection;
using NetArchTest.Rules;

namespace Aegon.Modules.Bacen.ArchitectureTests;

public class ModuleTests
{
    private static readonly Assembly BacenAssembly = AssemblyReference.Assembly;

    [Fact]
    public void Bacen_ShouldNotReferenceAnyOtherModule()
    {
        BacenAssembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("Aegon.Modules.", StringComparison.Ordinal) &&
                           !name.StartsWith("Aegon.Modules.Bacen", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void Domain_ShouldNotDependOnFeatures()
    {
        TestResult result = Types.InAssembly(BacenAssembly)
            .That()
            .ResideInNamespace("Aegon.Modules.Bacen.Domain")
            .ShouldNot()
            .HaveDependencyOn("Aegon.Modules.Bacen.Features")
            .GetResult();

        (result.FailingTypeNames ?? []).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Aegon.Modules.Bacen.Domain")]
    [InlineData("Aegon.Modules.Bacen.Application")]
    [InlineData("Aegon.Modules.Bacen.Features")]
    public void BusinessCode_ShouldNotDependOnInfrastructure(string layer)
    {
        TestResult result = Types.InAssembly(BacenAssembly)
            .That()
            .ResideInNamespace(layer)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Aegon.Modules.Bacen.Infrastructure",
                "System.Xml",
                "Npgsql",
                "Dapper")
            .GetResult();

        (result.FailingTypeNames ?? []).ShouldBeEmpty();
    }
}
