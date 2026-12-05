using System.Reflection;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Infrastructure;

namespace Aegon.Modules.Example.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = typeof(Example.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(Item).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(ExampleModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(Example.Presentation.AssemblyReference).Assembly;
}
