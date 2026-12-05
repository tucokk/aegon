using System.Reflection;

namespace Aegon.Modules.Example.Presentation;

public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}