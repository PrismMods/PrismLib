using System.IO;
using UnityEngine;
using Facet;

namespace PrismLib.UI.Toolkit
{
    /* The Prism suite's look: Celestine's menu (its MenuStyles.cs), one quiet dark grey where tonal fills
       and space part things instead of lines. Controls are a step lighter than the window, fields a step
       darker, hover a step lighter again; 3px corners, pill switches, the accent only on state. Every
       theme PrismLib.UI makes wears it, and a Facet-native host (Quartz) dresses its own theme with Wear.
       Each mod keeps its accent. */
    public static partial class Suite
    {
        /// SUIT, Celestine's menu face, from the game's celestine/Fonts, for HostOptions.SansFonts. Null without
        /// it: a host that names files gives up Facet's own list, which the Steam runtime on Linux depends on.
        public static string[][] SansFonts()
        {
            try
            {
                // dataPath is <game>/…_Data, or <game>/….app/Contents/Resources/Data on a Mac.
                for (var d = new DirectoryInfo(Application.dataPath); d != null; d = d.Parent)
                {
                    string dir = Path.Combine(Path.Combine(d.FullName, "celestine"), "Fonts");
                    string regular = Path.Combine(dir, "SUIT-Regular.ttf");
                    if (File.Exists(regular)) return new[] { new[] { regular, Path.Combine(dir, "SUIT-Bold.ttf") } };
                }
            }
            catch (System.Exception e) { Ui.Log("Suite: no SUIT font: " + e.Message); }
            return null;
        }

        // SUIT has no window icons (✕ ▾ ▸ ↶ ↷). Elsewhere the monospace face behind it draws them; Consolas has not got
        // them all, so on Windows its symbol face stands behind both. For a host whose SansFonts is SansFonts().
        internal static void AddSymbols(Host host)
        {
            const string file = @"C:\Windows\Fonts\seguisym.ttf";
            try
            {
                if (host.SansFonts == null || !File.Exists(file)) return;
                var sans = Fonts.Regular(host);
                if (sans == null || sans.fallbackFontAssetTable == null) return;
                if (_symbols == null)
                    _symbols = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset(file, 0, 64, 6,
                        UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 512, 512);
                if (_symbols != null && !sans.fallbackFontAssetTable.Contains(_symbols)) sans.fallbackFontAssetTable.Add(_symbols);
            }
            catch (System.Exception e) { Ui.Log("Suite: no symbol font: " + e.Message); }
        }
        private static UnityEngine.TextCore.Text.FontAsset _symbols;

        /// A copy of `from` for a card that floats over the game (Celestine's notice card): every step
        /// lighter, so its buttons and switches still stand off the lighter card.
        internal static Theme Floating(Theme from)
        {
            var t = new Theme();
            t.Accent = from.Accent;
            var w = t.Twin;
            w[Role.Panel] = RaisedHover; w[Role.Line] = CardEdge;
            w[Role.RowHover] = Grey(0x3E); w[Role.RowAlt] = Grey(0x48); w[Role.Off] = Grey(0x4C);
            return t;
        }

    }
}
