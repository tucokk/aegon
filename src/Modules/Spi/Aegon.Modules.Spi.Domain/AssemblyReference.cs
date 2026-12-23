using System.Reflection;

namespace Aegon.Modules.Spi.Domain;

public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
