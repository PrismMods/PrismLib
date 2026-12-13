using System;
using System.Collections.Generic;
using System.Reflection;

namespace PrismLib.UI.Toolkit
{
    /* Under the Celestine loader, the loader restarts the game: it knows whether Steam started this run
       and goes back the same way, with itself loaded. Found by reflection, so PrismLib runs without it.
       Plain BCL: tools/PrismLibTest.cs compiles this file. */
    internal static class LoaderRestart
    {
        /// False when no loaded assembly offers a restart (another loader, or a Celestine older than
        /// GameRestart): the caller restarts by itself. True when Celestine took it: `error` is null and
        /// the game is quitting, or says why the game stays up.
        public static bool Try(IEnumerable<Assembly> loaded, out string error)
        {
            error = null;
            foreach (var a in loaded)
            {
                MethodInfo now;
                try
                {
                    var t = a.GetType("Celestine.GameRestart", false);
                    now = t != null ? t.GetMethod("Now", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null) : null;
                }
                catch { continue; }
                if (now == null || now.ReturnType != typeof(string)) continue;
                try { error = (string)now.Invoke(null, null); }
                catch (Exception e) { error = (e.InnerException ?? e).Message; }
                return true;
            }
            return false;
        }
    }
}
