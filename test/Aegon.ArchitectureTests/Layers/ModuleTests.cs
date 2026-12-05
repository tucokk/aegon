using System.Reflection;
using Aegon.ArchitectureTests.Abstractions;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Infrastructure;
using Aegon.Modules.Spi.Infrastructure;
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

        IEnumerable<string> otherModules = exampleAssemblies
            .SelectMany(assembly => assembly.GetReferencedAssemblies())
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("Aegon.Modules.", StringComparison.Ordinal) &&
                           !name.StartsWith(ExampleNamespace, StringComparison.Ordinal))
            .Distinct();

        otherModules.Should().BeEmpty();
    }

    [Fact]
    public void SpiModule_ShouldNotReferenceAnyOtherModule()
    {
        List<Assembly> spiAssemblies =
        [
            Modules.Spi.Domain.AssemblyReference.Assembly,
            Modules.Spi.Application.AssemblyReference.Assembly,
            Modules.Spi.Presentation.AssemblyReference.Assembly,
            typeof(SpiModule).Assembly
        ];

        IEnumerable<string> otherModules = spiAssemblies
            .SelectMany(assembly => assembly.GetReferencedAssemblies())
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => name.StartsWith("Aegon.Modules.", StringComparison.Ordinal) &&
                           !name.StartsWith("Aegon.Modules.Spi", StringComparison.Ordinal))
            .Distinct();

        otherModules.Should().BeEmpty();
    }
}
