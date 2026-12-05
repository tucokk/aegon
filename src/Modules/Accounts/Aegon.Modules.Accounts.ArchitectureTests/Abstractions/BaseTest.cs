using System.Reflection;
using Aegon.Modules.Accounts.Infrastructure;

namespace Aegon.Modules.Accounts.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = Accounts.Application.AssemblyReference.Assembly;

    protected static readonly Assembly DomainAssembly = Accounts.Domain.AssemblyReference.Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(AccountsModule).Assembly;

    protected static readonly Assembly PresentationAssembly = Accounts.Presentation.AssemblyReference.Assembly;
}
