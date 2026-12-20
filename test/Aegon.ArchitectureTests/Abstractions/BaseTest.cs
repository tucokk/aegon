using System.Reflection;

namespace Aegon.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected const string ExampleNamespace = "Aegon.Modules.Example";

    protected static List<string> GetForbiddenModuleReferences(IEnumerable<Assembly> assemblies, string moduleName) =>
        GetForbiddenModuleReferences(
            assemblies
                .SelectMany(assembly => assembly.GetReferencedAssemblies())
                .Select(reference => reference.Name ?? string.Empty),
            moduleName);

    protected static List<string> GetForbiddenModuleReferences(IEnumerable<string> referenceNames, string moduleName)
    {
        string ownPrefix = $"Aegon.Modules.{moduleName}";

        return referenceNames
            .Where(name => name.StartsWith("Aegon.Modules.", StringComparison.Ordinal) &&
                           !IsOwnModule(name, ownPrefix) &&
                           !name.EndsWith(".PublicApi", StringComparison.Ordinal))
            .Distinct()
            .ToList();
    }

    protected static List<string> GetReferencesToModule(IEnumerable<Assembly> assemblies, string moduleName) =>
        assemblies
            .SelectMany(assembly => assembly.GetReferencedAssemblies())
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => IsOwnModule(name, $"Aegon.Modules.{moduleName}"))
            .Distinct()
            .ToList();

    private static bool IsOwnModule(string name, string ownPrefix) =>
        name.Equals(ownPrefix, StringComparison.Ordinal) ||
        name.StartsWith(ownPrefix + ".", StringComparison.Ordinal);
}
