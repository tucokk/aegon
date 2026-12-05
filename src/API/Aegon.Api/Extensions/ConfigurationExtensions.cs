namespace Aegon.Api.Extensions;

internal static class ConfigurationExtensions
{
    extension(IConfigurationBuilder configurationBuilder)
    {
        internal void AddModuleConfiguration(string[] modules)
        {
            foreach (var module in modules)
            {
                configurationBuilder.AddJsonFile($"modules.{module}.json", false, true);
                configurationBuilder.AddJsonFile($"modules.{module}.Development.json", true, true);
            }
        }
    }
}