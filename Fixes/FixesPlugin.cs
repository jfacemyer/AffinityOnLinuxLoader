using System;
using System.Collections.Generic;
using HarmonyLib;
using AolLoader;
using AolLoader.Core;
using AolLoader.Settings;

namespace AolFixes
{
    /// <summary>
    /// Affinity on Linux fixes: bug fixes for running Affinity under Wine
    /// </summary>
    public class FixesPlugin : AffinityPlugin
    {
        public const string PluginId = "fixes";
        public const string ColorPickerMagnifierFixKey = "color_picker_magnifier_fix";
        public const string ColorPickerModeKey = "color_picker_sampling_mode";
        public const string SettingPinPluginHost = "pin_plugin_host";
        public const string SettingContextBarItemStyle = "context_bar_item_style_fix";
        public const string SettingSubToolColumns = "sub_tool_columns_fix";
        public const string SettingMainWindowLoaded = "main_window_loaded_fix";
        public const string SettingUnitEditorTabSelect = "number_field_tab_select_fix";
        public const string SettingDocumentTitle = "document_title_in_menu_bar";

        public override PluginSettingsDefinition DefineSettings()
        {
            return new PluginSettingsDefinition(PluginId)
                .AddSection("Patches")
                .AddEnum(ColorPickerMagnifierFixKey, "Color picker: Wayland zoom magnifier fix",
                    new List<EnumOption>
                    {
                        new EnumOption("auto", "Auto"),
                        new EnumOption("enabled", "Enabled"),
                        new EnumOption("disabled", "Disabled")
                    },
                    defaultValue: "auto",
                    restartRequired: true,
                    description: "Patch the color picker zoom preview to work under Wayland. This should only be enabled when running under Wayland or XWayland, enabling this on X11 desktop environments will prevent the zoom preview from displaying content outside the bounds of the window canvas.\n- **Auto:** Automatically apply if Wayland or XWayland is detected.\n- **Enabled:** Always apply.\n- **Disabled:** Never apply.")
                .AddEnum(ColorPickerModeKey, "Color picker: color value sampling mode",
                    new List<EnumOption>
                    {
                        new EnumOption("native", "Native"),
                        new EnumOption("exact", "Exact")
                    },
                    defaultValue: "native",
                    description: "- **Native:** Use Affinity's built-in color sampling. Colors sampled within the canvas bounds will use the native document color space, but the color of the highlighted pixel in the zoom preview may differ slightly from the actual color value sampled.\n- **Exact:** Pick the exact color of the highlighted pixel in the zoom preview. Samples from a screen capture in sRGB rather than the document's native color space. May be more intuitive, but not recommended when editing documents using CMYK or wide-gamut color spaces.")
                .AddBool(SettingContextBarItemStyle, "Context toolbar: Fix empty Leading dropdown",
                    defaultValue: true,
                    restartRequired: true,
                    description: "Affinity 3.3 gives the text context toolbar's Leading dropdown items an empty template, so the list opens with nothing in it. Base those item styles on the standard dropdown item style instead. Does nothing once Affinity's own style has content.")
                .AddBool(SettingSubToolColumns, "Sub-tool panel: Keep its columns across studio switches",
                    defaultValue: true,
                    restartRequired: true,
                    description: "A studio switch gives the sub-tool panel the main tool pane's column count, so with a one-column tool pane the shape tools come back as one column running the height of the window until the next tool change. Put back the sub-tool panel's own rule (two columns for more than ten sub-tools) after a studio switch.")
                .AddBool(SettingUnitEditorTabSelect, "Number fields: Select the value on Tab",
                    defaultValue: true,
                    restartRequired: true,
                    description: "Tab and Shift-Tab into a number field, such as those in the Transform panel, only put a focus ring on it: the value is not selected, though typing still replaces it. Start editing the field instead, so its value comes up selected, as it does on a click.")
                .AddBool(SettingMainWindowLoaded, "Settings: Save preferences on exit",
                    defaultValue: true,
                    restartRequired: true,
                    description: "Affinity's package check throws under Wine, which stops it saving preferences on exit. Answer the check with \"no previous package\" instead. On Affinity 3.2.3 this opens the WebView2 onboarding page, which crashes; turn it off there.")
                .AddBool(SettingDocumentTitle, "Menu bar: Show the document's name",
                    defaultValue: true,
                    restartRequired: true,
                    description: "Affinity names its window only \"Affinity\", so the active document's name shows only on its tab. Show it in the empty part of the menu bar as well, between the menus and the window buttons.")
                .AddSection("Crash Fixes")
                .AddBool(SettingPinPluginHost, "Keep the plugin host loaded",
                    defaultValue: true,
                    restartRequired: true,
                    description: "Hold a reference to libplugins.dll so it is never unloaded. Affinity frees its plugin host during a session and then calls back into it, which crashes the application with an access violation. Holding the module keeps the released code mapped so the stale call still lands on real instructions.");
        }

        public override void OnLoad(IPluginContext context)
        {
            if (context.Settings.GetEffectiveValue<bool>(SettingPinPluginHost))
            {
                Patches.PluginHostPin.Apply();
            }
            else
            {
                Logger.Info("Skipping plugin host hold (setting: disabled)");
            }
        }

        public override void OnPatch(Harmony harmony, IPluginContext context)
        {
            if (context.Settings.GetEffectiveValue<bool>(SettingMainWindowLoaded))
            {
                context.Patch("MainWindowLoaded fix",
                    h => Patches.MainWindowLoadedPatch.ApplyPatches(h));
            }
            else
            {
                Logger.Info("Skipping MainWindowLoaded fix (setting: disabled)");
            }

            if (context.Settings.GetEffectiveValue<bool>(SettingContextBarItemStyle))
            {
                context.Patch("ContextBarItemStyle fix",
                    h => Patches.ContextBarItemStylePatch.ApplyPatches(h));
            }
            else
            {
                Logger.Info("Skipping ContextBarItemStyle fix (setting: disabled)");
            }

            if (context.Settings.GetEffectiveValue<bool>(SettingSubToolColumns))
            {
                context.Patch("SubToolColumns fix",
                    h => Patches.SubToolColumnsPatch.ApplyPatches(h));
            }
            else
            {
                Logger.Info("Skipping SubToolColumns fix (setting: disabled)");
            }

            if (context.Settings.GetEffectiveValue<bool>(SettingDocumentTitle))
            {
                context.Patch("Document title in the menu bar",
                    h => Patches.DocumentTitlePatch.ApplyPatches(h));
            }
            else
            {
                Logger.Info("Skipping document title in the menu bar (setting: disabled)");
            }

            var magnifierFix = context.Settings.GetEffectiveValue<string>(ColorPickerMagnifierFixKey);
            bool applyMagnifierFix = magnifierFix == "enabled" ||
                (magnifierFix == "auto" && IsWaylandSession());

            if (applyMagnifierFix)
            {
                context.Patch("ColorPicker Wayland fix",
                    h => Patches.ColorPickerWaylandPatch.ApplyPatches(h));
            }
            else
            {
                Logger.Info("Skipping ColorPicker Wayland fix (setting: " + magnifierFix + ")");
            }
        }

        public override void OnUiReady(IPluginContext context)
        {
            if (context.Settings.GetEffectiveValue<bool>(SettingUnitEditorTabSelect))
                Patches.UnitEditorTabSelectPatch.Apply();
            else
                Logger.Info("Skipping number field Tab fix (setting: disabled)");
        }

        /// <summary>
        /// Whether the desktop session is Wayland; Wine itself may be running on XWayland.
        /// Wine 11.16 and later leave WAYLAND_DISPLAY out of the Windows environment, but
        /// pass the XDG session variables through with a WINE_HOST_ prefix.
        /// </summary>
        private static bool IsWaylandSession()
        {
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
                return true;

            foreach (var name in new[] { "WINE_HOST_XDG_SESSION_TYPE", "XDG_SESSION_TYPE" })
            {
                if (string.Equals(Environment.GetEnvironmentVariable(name), "wayland", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
