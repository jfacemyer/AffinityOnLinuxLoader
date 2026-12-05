using AolLoader.Settings;

namespace AolLoader
{
    /// <summary>
    /// A plugin that makes its own settings store instead of the loader's default one.
    /// The plugins made for AffinityPluginLoader use it, through the compatibility layer,
    /// so that their stores keep that loader's type, folder and environment variables.
    /// </summary>
    public interface ISettingsStoreFactory
    {
        SettingsStore CreateSettingsStore(PluginSettingsDefinition definition);
    }
}
