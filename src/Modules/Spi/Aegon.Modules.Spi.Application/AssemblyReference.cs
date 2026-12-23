using System.Reflection;

namespace Aegon.Modules.Spi.Application;

public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
