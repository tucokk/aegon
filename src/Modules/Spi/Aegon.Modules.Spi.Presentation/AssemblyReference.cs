using System.Reflection;

namespace Aegon.Modules.Spi.Presentation;

public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
