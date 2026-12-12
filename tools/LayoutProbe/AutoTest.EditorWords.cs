// The layout editor's own words stay PrismLib's whoever else translates them, and it has no mod filter.
using System.Collections;
using System.Linq;
using PrismLib.UI.Toolkit;
using UnityEngine.UIElements;

namespace LayoutProbe
{
    sealed partial class AutoTest
    {
        // Stands in for a mod whose table maps the editor's words to another sense (Quartz's "Undo").
        static bool _wrongWords;
        static bool _wrongAdded;

        static string ButtonText(VisualElement root, string name) => root?.Q<Button>(name)?.text;

        IEnumerator EditorWordsChecks()
        {
            if (!_wrongAdded)
            {
                _wrongAdded = true;
                Words.AddTranslator(s => _wrongWords && (s == "Undo" || s == "Redo") ? "WRONG" : null);
            }
            var wasLanguage = Words.Language;
            var host = Facet.Host.Named(PrismHost.Owner(Words.Self));
            _wrongWords = true;
            try
            {
                foreach (var lang in new[] { "en", "ko" })
                {
                    Words.Language = () => lang;
                    host?.RelabelSurfaces();   // what a language switch does to an open window
                    Editor.Reload();
                    yield return Frames(2);
                    string got = ButtonText(Root, "layout-undo") + " | " + ButtonText(Root, "layout-redo");
                    string want = lang == "en" ? "Undo | Redo" : "실행 취소 | 다시 실행";
                    Check(got == want, lang == "en" ? "layout editor: Undo and Redo stay in PrismLib's words"
                                                    : "and in PrismLib's Korean after a language flip", got);
                }
            }
            finally { _wrongWords = false; Words.Language = wasLanguage; }
            host?.RelabelSurfaces();
            Editor.Reload();
            yield return Frames(2);

            // A mod built against 1.0 still sets Filter: every element stays lit and movable.
            Editor.Filter = "Nobody"; Editor.Reload();
            yield return Frames(2);
            Check(Root.Q("layout-filter") == null && Root.Query("layout-frame").ToList().All(f => f.resolvedStyle.opacity == 1f),
                  "layout editor: no mod filter, every element lit");
            Editor.Filter = null;
        }
    }
}
