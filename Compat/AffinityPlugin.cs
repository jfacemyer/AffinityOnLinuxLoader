using System;
using HarmonyLib;
using AffinityPluginLoader.Settings;

// AffinityPluginLoader's plugin API, as plugins built for it reference it. Each type has the
// same name, namespace and member signatures as in AffinityPluginLoader 0.3, because a
// compiled plugin finds a member by exactly those. Bridge.cs connects them to the loader.

namespace AffinityPluginLoader
{
    /// <summary>Base class of an AffinityPluginLoader plugin.</summary>
    public abstract class AffinityPlugin
    {
        public virtual void OnLoad(IPluginContext context) { }
        public virtual void OnPatch(Harmony harmony, IPluginContext context) { }
        public virtual void OnServicesReady(IPluginContext context) { }
        public virtual void OnReady(IPluginContext context) { }
        public virtual void OnUiReady(IPluginContext context) { }
        public virtual void OnStartupComplete(IPluginContext context) { }
        public virtual PluginSettingsDefinition DefineSettings() => null;
        public virtual string GetCustomPreferencesXaml() => null;
    }

    public interface IPluginContext
    {
        SettingsStore Settings { get; }
        Harmony Harmony { get; }
        LoadStage CurrentStage { get; }
        void Patch(string description, Action<Harmony> patchAction);
        void Log(string message);
        void LogWarning(string message);
        void LogError(string message, Exception ex = null);
    }

    public enum LoadStage
    {
        Load = 0,
        Patch = 1,
        ServicesReady = 2,
        Ready = 3,
        UiReady = 4,
        StartupComplete = 5
    }
}
