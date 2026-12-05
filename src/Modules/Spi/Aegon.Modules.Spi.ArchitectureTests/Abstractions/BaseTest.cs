using System.Reflection;
using Aegon.Modules.Spi.Infrastructure;

namespace Aegon.Modules.Spi.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = Spi.Application.AssemblyReference.Assembly;

    protected static readonly Assembly DomainAssembly = Spi.Domain.AssemblyReference.Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(SpiModule).Assembly;

    protected static readonly Assembly PresentationAssembly = Spi.Presentation.AssemblyReference.Assembly;
}
