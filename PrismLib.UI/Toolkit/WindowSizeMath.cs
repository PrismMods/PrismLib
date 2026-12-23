using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PrismLib.UI.Toolkit
{
    /* Which sizes WindowSizes adds to the game's resolution list, and which of them all it shows. Free of Unity, like LayoutMath, so
       tools/PrismLibTest.cs checks it offline. A size is {width, height} in pixels. */
    internal static class WindowSizeMath
    {
        public const string Default = "1280x720, 1920x1080, 2560x1440, 3840x2160";
        // Below this ADOStartup.FixResolution resets the window at the next launch.
        public const int MinWidth = 640, MinHeight = 360;
        /// 28 points: 56 px on a Retina Mac, with a little spare.
        public const int TitleBar = 64;

        // Whole numbers of up to five digits: a longer one must not be read from its middle.
        private static readonly Regex Size = new Regex("(?<![0-9])([0-9]{1,5}) *[xX\u00d7] *([0-9]{1,5})(?![0-9])");

        /// Every WIDTHxHEIGHT in the text, in its order. Null (never set) reads as the default list.
        public static List<int[]> Parse(string text)
        {
            var found = new List<int[]>();
            foreach (Match m in Size.Matches(text ?? Default))
            {
                int w = int.Parse(m.Groups[1].Value), h = int.Parse(m.Groups[2].Value);
                if (w < MinWidth || h < MinHeight) continue;
                // A Retina window is a whole number of points, so an odd size opens one pixel larger; video needs even sizes too.
                found.Add(new[] { w + w % 2, h + h % 2 });
            }
            return found;
        }

        /// The sizes in the text that fit the area and that the game does not list itself, each once.
        public static List<int[]> Extra(ICollection<int[]> listed, string text, int areaWidth, int areaHeight)
        {
            var extra = new List<int[]>();
            foreach (var s in Parse(text))
                if (s[0] <= areaWidth && s[1] <= areaHeight && !Has(listed, s) && !Has(extra, s)) extra.Add(s);
            return extra;
        }

        /// Whether a size has the shape "16:9" names. 3% either way: a 21:9 screen is 2.37 to 2.4 wide, not 2.33,
        /// while 16:10 (1.6) must stay clear of a notched Mac's 1.54 and of 5:3. No ratio, or garbage, lists everything.
        public static bool Shown(int width, int height, string ratio)
        {
            string[] sides = (ratio ?? "").Split(':');
            int w, h;
            if (sides.Length != 2 || !int.TryParse(sides[0], out w) || !int.TryParse(sides[1], out h) || w <= 0 || h <= 0) return true;
            return Math.Abs((double)width * h / ((double)height * w) - 1) <= 0.03;
        }

        private static bool Has(ICollection<int[]> sizes, int[] size)
        {
            foreach (var s in sizes) if (s[0] == size[0] && s[1] == size[1]) return true;
            return false;
        }
    }
}
