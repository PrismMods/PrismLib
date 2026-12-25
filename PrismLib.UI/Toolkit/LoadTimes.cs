using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PrismLib.UI.Toolkit
{
    /* How long LoadBar's fill should take: the game reports no progress while a load holds it, so a load is expected
       to take what it took last time, or for a level never loaded, its size at the speed the last one loaded. Free of
       Unity, so tools/PrismLibTest.cs checks it offline. */
    internal sealed class LoadTimes
    {
        public const float Guess = 3f;

        private readonly string _path;   // null: known for this run only
        private readonly Dictionary<string, float> _times = new Dictionary<string, float>();

        public LoadTimes(string path)
        {
            _path = path;
            try
            {
                if (path == null || !File.Exists(path)) return;
                foreach (var line in File.ReadAllLines(path))
                {
                    int tab = line.LastIndexOf('\t');
                    float v;
                    if (tab > 0 && float.TryParse(line.Substring(tab + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                        _times[line.Substring(0, tab)] = v;
                }
            }
            catch { }
        }

        /// `kind` groups loads that take alike; `level` is the level's file, or null; `bytes` its size, 0 when unknown.
        public float Expect(string kind, string level, long bytes)
        {
            float t, perMb;
            if (_times.TryGetValue(kind + "|" + level, out t)) return t;
            if (bytes > 0 && _times.TryGetValue("rate|" + kind, out perMb))
            {
                t = perMb * bytes / 1048576f;
                return t < 0.5f ? 0.5f : t;
            }
            return _times.TryGetValue("last|" + kind, out t) ? t : Guess;
        }

        public void Learn(string kind, string level, long bytes, float took)
        {
            _times[kind + "|" + level] = took;
            _times["last|" + kind] = took;
            if (bytes > 0) _times["rate|" + kind] = took / (bytes / 1048576f);
            if (_path == null) return;
            try
            {
                var lines = new List<string>(_times.Count);
                foreach (var kv in _times) lines.Add(kv.Key + "\t" + kv.Value.ToString("0.###", CultureInfo.InvariantCulture));
                File.WriteAllLines(_path, lines.ToArray());
            }
            catch { }
        }
    }
}
