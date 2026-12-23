using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace PrismLib.UI.Toolkit
{
    /* Adds sizes to the game's own Resolution setting, and can narrow it to one shape. The game lists Screen.resolutions, the display's
       full-screen modes, and a MacBook has no 16:9 one, so a window that fills a video frame could not be
       picked. The game still previews, applies and (through Unity) saves the size.

       The mod applies the patches (PrismLib.UI has no Harmony), like InputGate and FontFix. */
    public static class WindowSizes
    {
        private const int Unpicked = -100;   // SettingsMenu.resolutionIndex before any choice: it then reads the real window
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private static string _installedBy, _logged;
        private static MethodInfo _list;
        private static FieldInfo _cached;

        /// The sizes to offer, as text ("1920x1080, 2560x1440"): PrismLib's window.sizes, copied in by each
        /// mod's bridge every frame. Null reads as the default list, "" as none.
        public static string List;

        /// The one shape to list ("16:9"), the game's own sizes included: PrismLib's window.ratio, copied in with
        /// List. Null or empty lists every shape.
        public static string Ratio;

        public static void EnsureInstalled(string owner, Action<MethodBase, MethodInfo, string> patch)
        {
            if (_installedBy != null || patch == null) return;
            _installedBy = owner ?? "?";
            Type menu = Type.GetType("SettingsMenu, Assembly-CSharp"), row = Type.GetType("PauseSettingButton, Assembly-CSharp");
            _list = menu?.GetProperty("resolutions", Any)?.GetGetMethod(true);
            _cached = row?.GetField("CachedValue", Any);
            var update = row == null ? null : menu?.GetMethod("UpdateSetting", Any, null, new[] { row, menu.GetNestedType("Interaction", BindingFlags.Public | BindingFlags.NonPublic) ?? typeof(void) }, null);
            if (_list == null || _list.ReturnType != typeof(Resolution[]) || _cached == null || update == null
                || menu.GetField("resolutionIndex", Any)?.FieldType != typeof(int))
            {
                Ui.Log("WindowSizes: this game's resolution setting is not the one it knows, nothing added");
                return;
            }
            try
            {
                // The list last: a longer list is only safe with the other two in place.
                patch(update, Own(nameof(UpdatePrefix)), "prefix");
                patch(update, Own(nameof(UpdatePostfix)), "postfix");
                patch(_list, Own(nameof(ListPostfix)), "postfix");
                Ui.Log("WindowSizes: installed by " + _installedBy);
            }
            catch (Exception e) { Ui.Log("WindowSizes: could not patch the resolution setting — " + e.Message); }
        }

        public static void Uninstalled(string owner) { if (_installedBy == owner) _installedBy = null; }

        private static MethodInfo Own(string name) => typeof(WindowSizes).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);

        // The game finds a previewed size again by its place in the list, and reads outside it once the size has left.
        private static void UpdatePrefix(object __instance, Component setting, ref int ___resolutionIndex)
        {
            ___resolutionIndex = Unpicked;
            if (setting == null || setting.name != "resolution") return;
            object picked = _cached.GetValue(setting);
            if (picked is Resolution && Array.IndexOf((Resolution[])_list.Invoke(__instance, null), (Resolution)picked) < 0)
                _cached.SetValue(setting, null);
        }

        // It also keeps an index into a list that can change length, or lose our sizes with the patches.
        private static void UpdatePostfix(ref int ___resolutionIndex) => ___resolutionIndex = Unpicked;

        private static void ListPostfix(ref Resolution[] __result)
        {
            if (__result == null || __result.Length == 0) return;
            try { __result = WithExtra(__result); }
            catch (Exception e) { LogOnce("WindowSizes: could not read the display, nothing added — " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]   // an engine without DisplayInfo fails here, inside the catch
        private static Resolution[] WithExtra(Resolution[] game)
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            bool windowed = Screen.fullScreenMode == FullScreenMode.Windowed;
            int width = windowed ? display.workArea.width : display.width;
            int height = windowed ? display.workArea.height - WindowSizeMath.TitleBar : display.height;

            var listed = new List<int[]>();
            foreach (var r in game) listed.Add(new[] { r.width, r.height });
            var all = new List<Resolution>(game);
            foreach (var size in WindowSizeMath.Extra(listed, List, width, height))
            {
                Resolution r = game[0];   // with its refresh rate: the game compares whole entries, so ours must be the same on every call
                r.width = size[0];
                r.height = size[1];
                all.Add(r);
            }
            int added = all.Count - game.Length;
            // The size in use stays, or the row would show the nearest one left as if it were picked. An empty list breaks the game.
            var shown = all.FindAll(r => WindowSizeMath.Shown(r.width, r.height, Ratio) || (r.width == Screen.width && r.height == Screen.height));
            if (shown.Count > 0) all = shown;
            LogOnce("WindowSizes: " + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode + ", display " + display.width + "x" + display.height
                    + ", work area " + display.workArea.width + "x" + display.workArea.height + ", " + added + " size(s) added, " + all.Count + " listed");
            all.Sort((a, b) => a.width != b.width ? a.width.CompareTo(b.width) : a.height.CompareTo(b.height));
            return all.ToArray();
        }

        private static void LogOnce(string line)
        {
            if (line == _logged) return;
            _logged = line;
            Ui.Log(line);
        }
    }
}
