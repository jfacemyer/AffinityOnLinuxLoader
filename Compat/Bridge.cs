using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using A = AolLoader;
using S = AffinityPluginLoader.Settings;

namespace AffinityPluginLoader.Compat
{
    /// <summary>
    /// Called by the loader for each assembly in aol/apl-plugins: wraps each
    /// AffinityPluginLoader plugin in it as one of the loader's own plugins.
    /// </summary>
    public static class Bridge
    {
        public static IList<A.AffinityPlugin> Adapt(Assembly assembly, string configDirectory)
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                // Some types need something that is not here; the plugin classes may not.
                types = ex.Types.Where(t => t != null).ToArray();
                A.Core.Logger.Warning($"{assembly.GetName().Name}: some types did not load: " +
                    string.Join("; ", ex.LoaderExceptions.Select(e => e.Message).Distinct()));
            }
            var adapted = new List<A.AffinityPlugin>();
            foreach (var type in types.Where(t => !t.IsAbstract && typeof(AffinityPlugin).IsAssignableFrom(t)))
            {
                try
                {
                    adapted.Add(new PluginAdapter((AffinityPlugin)Activator.CreateInstance(type), configDirectory));
                }
                catch (Exception ex)
                {
                    var inner = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                    A.Core.Logger.Error($"Failed to instantiate {type.Name}: {inner.Message}");
                }
            }
            return adapted;
        }
    }

    /// <summary>One AffinityPluginLoader plugin, run by the loader as its own.</summary>
    internal sealed class PluginAdapter : A.AffinityPlugin, A.ISettingsStoreFactory
    {
        private readonly string _configDirectory;
        private S.PluginSettingsDefinition _definition;
        private bool _defined;
        private ContextAdapter _context;

        internal AffinityPlugin Plugin { get; }

        public PluginAdapter(AffinityPlugin plugin, string configDirectory)
        {
            Plugin = plugin;
            _configDirectory = configDirectory;
        }

        /// <summary>Asked once and kept: a plugin may do work in DefineSettings.</summary>
        public override A.Settings.PluginSettingsDefinition DefineSettings()
        {
            if (!_defined)
            {
                _definition = Plugin.DefineSettings();
                _defined = true;
            }
            return _definition?.Inner;
        }

        public A.Settings.SettingsStore CreateSettingsStore(A.Settings.PluginSettingsDefinition definition) =>
            new S.SettingsStore(_definition, _configDirectory);

        public override string GetCustomPreferencesXaml() => Plugin.GetCustomPreferencesXaml();

        public override string ToString() => Plugin.GetType().Name;

        private ContextAdapter Wrap(A.IPluginContext context) =>
            _context ?? (_context = new ContextAdapter(context));

        public override void OnLoad(A.IPluginContext context) => Plugin.OnLoad(Wrap(context));
        public override void OnPatch(Harmony harmony, A.IPluginContext context) => Plugin.OnPatch(harmony, Wrap(context));
        public override void OnServicesReady(A.IPluginContext context) => Plugin.OnServicesReady(Wrap(context));
        public override void OnReady(A.IPluginContext context) => Plugin.OnReady(Wrap(context));
        public override void OnUiReady(A.IPluginContext context) => Plugin.OnUiReady(Wrap(context));
        public override void OnStartupComplete(A.IPluginContext context) => Plugin.OnStartupComplete(Wrap(context));
    }

    /// <summary>The loader's context, as an AffinityPluginLoader plugin expects it.</summary>
    internal sealed class ContextAdapter : IPluginContext
    {
        private readonly A.IPluginContext _inner;

        public ContextAdapter(A.IPluginContext inner)
        {
            _inner = inner;
        }

        public S.SettingsStore Settings => _inner.Settings as S.SettingsStore;
        public Harmony Harmony => _inner.Harmony;
        public LoadStage CurrentStage => (LoadStage)(int)_inner.CurrentStage;
        public void Patch(string description, Action<Harmony> patchAction) => _inner.Patch(description, patchAction);
        public void Log(string message) => _inner.Log(message);
        public void LogWarning(string message) => _inner.LogWarning(message);
        public void LogError(string message, Exception ex = null) => _inner.LogError(message, ex);
    }
}
