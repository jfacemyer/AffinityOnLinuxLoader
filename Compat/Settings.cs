using System.Collections.Generic;
using System.Linq;
using A = AolLoader.Settings;

namespace AffinityPluginLoader.Settings
{
    /// <summary>
    /// A plugin's settings, built with the same calls as in AffinityPluginLoader. Each call
    /// is passed on to the loader's own definition (Inner), which the loader's preferences
    /// page and settings store read.
    /// </summary>
    public class PluginSettingsDefinition
    {
        internal A.PluginSettingsDefinition Inner { get; }

        public string PluginId => Inner.PluginId;

        /// <summary>A copy of the elements; changing it changes nothing.</summary>
        public List<ISettingsElement> Elements => Inner.Elements.Select(Mirror.Of).ToList();

        public PluginSettingsDefinition(string pluginId)
        {
            Inner = new A.PluginSettingsDefinition(pluginId);
        }

        public PluginSettingsDefinition AddSection(string title)
        {
            Inner.AddSection(title);
            return this;
        }

        public PluginSettingsDefinition AddInlineText(string text)
        {
            Inner.AddInlineText(text);
            return this;
        }

        public PluginSettingsDefinition AddInlineMutedText(string text)
        {
            Inner.AddInlineMutedText(text);
            return this;
        }

        public PluginSettingsDefinition AddInlineXaml(string xaml, object dataContext = null)
        {
            Inner.AddInlineXaml(xaml, dataContext);
            return this;
        }

        public PluginSettingsDefinition AddBool(string key, string displayName,
            bool defaultValue = false, string description = null, bool restartRequired = false,
            string infoMessage = null)
        {
            Inner.AddBool(key, displayName, defaultValue, description, restartRequired, infoMessage);
            return this;
        }

        public PluginSettingsDefinition AddString(string key, string displayName,
            string defaultValue = "", string description = null, bool restartRequired = false,
            string infoMessage = null)
        {
            Inner.AddString(key, displayName, defaultValue, description, restartRequired, infoMessage);
            return this;
        }

        public PluginSettingsDefinition AddEnum(string key, string displayName,
            List<EnumOption> options, string defaultValue = null,
            string description = null, bool restartRequired = false,
            string infoMessage = null)
        {
            var inner = (options ?? new List<EnumOption>())
                .Select(o => new A.EnumOption(o.Value, o.DisplayName)).ToList();
            Inner.AddEnum(key, displayName, inner, defaultValue, description, restartRequired, infoMessage);
            return this;
        }

        public PluginSettingsDefinition AddSlider(string key, string displayName,
            double minimum, double maximum, double defaultValue = 0,
            int precision = 0, string description = null, bool restartRequired = false,
            string infoMessage = null)
        {
            Inner.AddSlider(key, displayName, minimum, maximum, defaultValue, precision,
                description, restartRequired, infoMessage);
            return this;
        }

        public PluginSettingsDefinition AddDropdownSlider(string key, string displayName,
            double minimum, double maximum, double defaultValue = 0,
            int precision = 0, string description = null, bool restartRequired = false,
            string infoMessage = null)
        {
            Inner.AddDropdownSlider(key, displayName, minimum, maximum, defaultValue, precision,
                description, restartRequired, infoMessage);
            return this;
        }

        public IEnumerable<SettingDefinition> GetSettings() =>
            Inner.GetSettings().Select(Mirror.Of).OfType<SettingDefinition>().ToList();
    }

    /// <summary>
    /// The settings store of an AffinityPluginLoader plugin: the loader's store, kept in
    /// aol/apl-config, read from APL__PLUGINID__KEY variables as before.
    /// </summary>
    public class SettingsStore : A.SettingsStore
    {
        public SettingsStore(PluginSettingsDefinition definition, string configDirectory)
            : base(definition.Inner, configDirectory, $"APL__{definition.PluginId.ToUpperInvariant()}__")
        {
        }

        /// <summary>Declared here, so that a plugin patching typeof(SettingsStore).Save
        /// patches this override, which runs only for these stores.</summary>
        public override void Save() => base.Save();
    }

    // The element types, as AffinityPluginLoader names them. PluginSettingsDefinition
    // hands out copies of the loader's elements in these types.

    public interface ISettingsElement { }

    public class SectionHeader : ISettingsElement
    {
        public string Title { get; set; }
    }

    public class InlineText : ISettingsElement
    {
        public string Text { get; set; }
    }

    public class InlineMutedText : ISettingsElement
    {
        public string Text { get; set; }
    }

    public class InlineXaml : ISettingsElement
    {
        public string Xaml { get; set; }
        public object DataContext { get; set; }
    }

    public abstract class SettingDefinition : ISettingsElement
    {
        public string Key { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public bool RestartRequired { get; set; }
        public string Section { get; set; }
        public string InfoMessage { get; set; }
    }

    public class BoolSetting : SettingDefinition
    {
        public bool DefaultValue { get; set; }
    }

    public class StringSetting : SettingDefinition
    {
        public string DefaultValue { get; set; } = "";
    }

    public class EnumSetting : SettingDefinition
    {
        public List<EnumOption> Options { get; set; } = new List<EnumOption>();
        public string DefaultValue { get; set; }
    }

    public class EnumOption
    {
        public string Value { get; set; }
        public string DisplayName { get; set; }

        public EnumOption() { }

        public EnumOption(string value, string displayName)
        {
            Value = value;
            DisplayName = displayName;
        }
    }

    public class SliderSetting : SettingDefinition
    {
        public double DefaultValue { get; set; }
        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public int Precision { get; set; }
    }

    public class DropdownSliderSetting : SettingDefinition
    {
        public double DefaultValue { get; set; }
        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public int Precision { get; set; }
    }

    internal static class Mirror
    {
        public static ISettingsElement Of(A.ISettingsElement e)
        {
            switch (e)
            {
                case A.SectionHeader h: return new SectionHeader { Title = h.Title };
                case A.InlineText t: return new InlineText { Text = t.Text };
                case A.InlineMutedText m: return new InlineMutedText { Text = m.Text };
                case A.InlineXaml x: return new InlineXaml { Xaml = x.Xaml, DataContext = x.DataContext };
                case A.BoolSetting b: return Common(b, new BoolSetting { DefaultValue = b.DefaultValue });
                case A.StringSetting s: return Common(s, new StringSetting { DefaultValue = s.DefaultValue });
                case A.EnumSetting en:
                    return Common(en, new EnumSetting
                    {
                        DefaultValue = en.DefaultValue,
                        Options = en.Options.Select(o => new EnumOption(o.Value, o.DisplayName)).ToList()
                    });
                case A.SliderSetting sl:
                    return Common(sl, new SliderSetting
                    {
                        DefaultValue = sl.DefaultValue, Minimum = sl.Minimum,
                        Maximum = sl.Maximum, Precision = sl.Precision
                    });
                case A.DropdownSliderSetting d:
                    return Common(d, new DropdownSliderSetting
                    {
                        DefaultValue = d.DefaultValue, Minimum = d.Minimum,
                        Maximum = d.Maximum, Precision = d.Precision
                    });
                default: return null;
            }
        }

        private static SettingDefinition Common(A.SettingDefinition from, SettingDefinition to)
        {
            to.Key = from.Key;
            to.DisplayName = from.DisplayName;
            to.Description = from.Description;
            to.RestartRequired = from.RestartRequired;
            to.Section = from.Section;
            to.InfoMessage = from.InfoMessage;
            return to;
        }
    }
}
