using System;
using System.Collections.Generic;
using System.Linq;
using A = AolLoader;

namespace AffinityPluginLoader.Core
{
    /// <summary>AffinityPluginLoader's logger: everything goes to the loader's log.</summary>
    public static class Logger
    {
        public enum LogLevel
        {
            DEBUG = 0,
            INFO = 1,
            WARNING = 2,
            ERROR = 3,
            NONE = 4
        }

        /// <summary>The loader starts its own log; nothing to do.</summary>
        public static void Initialize() { }

        /// <summary>The loader's own settings decide the logging; nothing to do.</summary>
        public static void ApplySettings(Settings.SettingsStore store) { }

        /// <summary>The loader closes its own log; nothing to do.</summary>
        public static void Shutdown() { }

        public static void Debug(string message) => A.Core.Logger.Debug(message);
        public static void Info(string message) => A.Core.Logger.Info(message);
        public static void Warning(string message) => A.Core.Logger.Warning(message);
        public static void Error(string message) => A.Core.Logger.Error(message);
        public static void Error(string message, Exception ex) => A.Core.Logger.Error(message, ex);
    }

    public class PluginInfo
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public string Author { get; set; }
        public string AssemblyName { get; set; }
        public string Description { get; set; }
        public bool HasSettings { get; set; }
        public string PluginId { get; set; }
    }

    /// <summary>
    /// What a plugin can ask of AffinityPluginLoader's plugin manager. Settings stores and
    /// instances are those of plugins made for AffinityPluginLoader; the loader's own
    /// plugins have other types and are not handed out here.
    /// </summary>
    public static class PluginManager
    {
        public static IReadOnlyList<PluginInfo> LoadedPlugins =>
            A.Core.PluginManager.LoadedPlugins.Select(p => new PluginInfo
            {
                Name = p.Name, Version = p.Version, Author = p.Author, AssemblyName = p.AssemblyName,
                Description = p.Description, HasSettings = p.HasSettings, PluginId = p.PluginId
            }).ToList().AsReadOnly();

        public static IReadOnlyDictionary<string, Settings.SettingsStore> PluginSettings =>
            A.Core.PluginManager.PluginSettings
                .Where(kv => kv.Value is Settings.SettingsStore)
                .ToDictionary(kv => kv.Key, kv => (Settings.SettingsStore)kv.Value, StringComparer.OrdinalIgnoreCase);

        public static LoadStage CurrentStage => (LoadStage)(int)A.Core.PluginManager.CurrentStage;

        public static Settings.SettingsStore GetSettingsStore(string pluginId) =>
            A.Core.PluginManager.GetSettingsStore(pluginId) as Settings.SettingsStore;

        public static AffinityPlugin GetPluginInstance(string pluginId) =>
            (A.Core.PluginManager.GetPluginInstance(pluginId) as Compat.PluginAdapter)?.Plugin;
    }
}

namespace AffinityPluginLoader.Native
{
    public static class NativeHook
    {
        public static T Hook<T>(IntPtr target, int prologueSize, T hook) where T : class =>
            A.Native.NativeHook.Hook(target, prologueSize, hook);
    }

    public static class NativePatch
    {
        public static bool TryGetSection(string moduleName, string sectionName, out IntPtr start, out int size) =>
            A.Native.NativePatch.TryGetSection(moduleName, sectionName, out start, out size);

        public static IntPtr Patch(string moduleName, string sectionName,
            byte[] pattern, byte[] replacement, byte[] mask = null) =>
            A.Native.NativePatch.Patch(moduleName, sectionName, pattern, replacement, mask);
    }

    public static class ComHook
    {
        public static T Hook<T>(IntPtr comObject, int vtableIndex, T hook) where T : class =>
            A.Native.ComHook.Hook(comObject, vtableIndex, hook);

        public static T GetMethod<T>(IntPtr comObject, int vtableIndex) where T : class =>
            A.Native.ComHook.GetMethod<T>(comObject, vtableIndex);
    }
}
