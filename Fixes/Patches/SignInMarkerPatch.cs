using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using AolLoader.Core;

namespace AolFixes.Patches
{
    /// <summary>
    /// Records which Canva sign-in this Affinity is waiting for, so the Affinity on Linux
    /// Manager's sign-in router can hand the browser's affinity:// link to this Affinity and
    /// to no other.
    ///
    /// Choosing Log in has CanvaSignInController ask Affinity's cloud services for the
    /// browser's address; OnGetAuthUrlSucceeded leaves the exchange id that address carries in
    /// m_exchangeId (a Guid). The link the browser hands back carries the same id, and
    /// ConsumeCallbackUrl drops, without a word, a link whose id is any other. With Affinity
    /// running in more than one prefix, nothing outside Affinity could tell which of them
    /// asked. After OnGetAuthUrlSucceeded the id is written to
    /// %LOCALAPPDATA%\AffinityOnLinux\sign-in-pending, replacing the one before: Affinity
    /// takes only its latest. The id is not a credential; the link's code is.
    /// </summary>
    public static class SignInMarkerPatch
    {
        private static FieldInfo _exchangeId;

        public static void ApplyPatches(Harmony harmony)
        {
            var serif = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "Serif.Affinity");
            var controller = serif?.GetType("Serif.Affinity.UI.CanvaSignInController");
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var method = controller?.GetMethod("OnGetAuthUrlSucceeded", any);
            _exchangeId = controller?.GetField("m_exchangeId", any);
            if (method == null || _exchangeId == null || _exchangeId.FieldType != typeof(Guid))
            {
                Logger.Warning("CanvaSignInController.OnGetAuthUrlSucceeded or m_exchangeId not found; " +
                               "sign-ins are not recorded for the manager's router");
                return;
            }
            harmony.Patch(method, postfix: new HarmonyMethod(typeof(SignInMarkerPatch), nameof(Postfix)));
        }

        public static string MarkerPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AffinityOnLinux", "sign-in-pending");
        }

        private static void Postfix(object __instance)
        {
            try
            {
                var id = (Guid)_exchangeId.GetValue(__instance);
                if (id == Guid.Empty)
                    return;
                var path = MarkerPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var staged = path + ".new";
                File.WriteAllText(staged, id.ToString("D") + "\n");
                if (File.Exists(path))
                    File.Replace(staged, path, null);
                else
                    File.Move(staged, path);
                Logger.Info("Recorded the sign-in this Affinity waits for, for the manager's router");
            }
            catch (Exception e)
            {
                Logger.Warning("Could not record the sign-in for the manager's router: " + e.Message);
            }
        }
    }
}
