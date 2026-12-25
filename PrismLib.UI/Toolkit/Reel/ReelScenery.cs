using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /// Overlapping glows that wander very slowly, like lit clouds.
    public sealed class ReelClouds
    {
        private const float Unit = 100f;
        private readonly VisualElement[] _puffs;
        private readonly ReelLook _look;
        private readonly float _strength;
        private Vector2 _area;

        public ReelClouds(VisualElement parent, ReelLook look, int count, float strength)
        {
            _look = look;
            _strength = strength;
            _puffs = new VisualElement[count];
            for (int i = 0; i < count; i++)
            {
                _puffs[i] = ReelKit.Picture("Cloud", parent, Background.FromTexture2D(ReelKit.Glow), Color.clear);
                _puffs[i].style.left = _puffs[i].style.top = 0f;
                _puffs[i].style.width = _puffs[i].style.height = Unit;
            }
        }

        public void Arrange(float width, float height) => _area = new Vector2(width, height);

        public void Idle(float shown)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _puffs.Length; i++)
            {
                // Golden-ratio offsets keep them apart without a pattern.
                float a = i * 0.618f % 1f, b = (i * 0.382f + 0.21f) % 1f;
                float x = 0.12f + a * 0.76f + Mathf.Sin(now * 0.047f + i * 2.1f) * 0.1f;
                float y = 0.15f + b * 0.7f + Mathf.Cos(now * 0.039f + i * 1.7f) * 0.12f;
                float wide = _area.y * (0.75f + 0.6f * (i * 0.47f % 1f));
                float stretch = 1.15f + 0.45f * b;
                // One size for good, scaled: only what is drawn changes, nothing is laid out again.
                ReelKit.Move(_puffs[i], _area.x * x - Unit * 0.5f, _area.y * y - Unit * 0.5f);
                ReelKit.Size(_puffs[i], wide * stretch / Unit, wide / Unit);
                Color tint = i % 3 == 0 ? _look.Button : i % 3 == 1 ? _look.Face : _look.Accent;
                float breathe = 0.75f + Mathf.Sin(now * 0.13f + i * 1.3f) * 0.25f;
                _puffs[i].style.unityBackgroundImageTintColor = ReelKit.Alpha(tint, _strength * breathe * shown);
            }
        }
    }

    /// Small shards floating about, each slowly turning on its own.
    public sealed class ReelShards
    {
        private struct Shard
        {
            // Home and drift in widths and heights of the area.
            public Vector2 Home, Drift;
            public float Size, Turn, Phase;
        }

        private readonly Shard[] _shards;
        private readonly VisualElement _root;
        private readonly ReelLook _look;

        public ReelShards(VisualElement parent, ReelLook look, int count = 46)
        {
            _look = look;
            _shards = new Shard[count];
            _root = ReelKit.Fill(ReelKit.Box("Field", parent));
            _root.generateVisualContent += Draw;
            var random = new System.Random(7);
            float Next(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
            for (int i = 0; i < count; i++)
            {
                float angle = Next(0f, Mathf.PI * 2f);
                _shards[i] = new Shard
                {
                    Home = new Vector2(Next(0f, 1f), Next(0f, 1f)),
                    Drift = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Next(0.004f, 0.016f),
                    Size = Next(3f, 9f),
                    Turn = Next(-22f, 22f),
                    Phase = Next(0f, 60f),
                };
            }
        }

        public void Step() => _root.MarkDirtyRepaint();

        private void Draw(MeshGenerationContext context)
        {
            Rect area = _root.contentRect;
            if (area.width < 1f || area.height < 1f) return;
            float now = Time.unscaledTime;
            ReelMesh.Begin();
            foreach (Shard s in _shards)
            {
                float age = now + s.Phase;
                float u = Mathf.Repeat(s.Home.x + s.Drift.x * now + Mathf.Sin(age * 0.31f) * 0.012f, 1f);
                float v = Mathf.Repeat(s.Home.y + s.Drift.y * now + Mathf.Cos(age * 0.27f) * 0.018f, 1f);
                // Fades out before wrapping to the other side.
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) * 14f);
                One(new Vector2(area.xMin + u * area.width, area.yMin + v * area.height), s.Size, (age * s.Turn + s.Phase * 6f) * Mathf.Deg2Rad,
                    _look.Bright, _look.Face, edge * (0.34f + Mathf.Sin(age * 0.8f) * 0.2f));
            }
            ReelMesh.End(context);
        }

        /// One shard into the mesh being drawn: a long crystal with a light and a dark half.
        public static void One(Vector2 at, float size, float turn, Color light, Color dark, float alpha)
        {
            var up = new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn));
            var side = new Vector2(up.y, -up.x);
            Vector2 tip = at + up * size, tail = at - up * size, wide = side * (size * 0.42f), raise = up * (size * 0.25f);
            Half(tip, tail, at + wide + raise, ReelKit.Alpha(light, alpha));
            Half(tip, tail, at - wide + raise, ReelKit.Alpha(dark, alpha));
        }

        private static void Half(Vector2 tip, Vector2 tail, Vector2 edge, Color tint) =>
            ReelMesh.Triangle(ReelMesh.Point(tip, tint), ReelMesh.Point(edge, tint), ReelMesh.Point(tail, tint));
    }

    /// A grid of one shape that keeps sliding one way. The mesh is built once per size; only its box moves, by less than a cell.
    public sealed class ReelPattern
    {
        private const float Cell = 46.4f, Radius = 7.2f;
        // Soft rim in place of antialiasing.
        private const float Rim = 1.2f;
        private readonly VisualElement _root;
        private readonly Vector2[] _shape;
        private readonly Vector2 _drift;
        private Vector2 _size;

        /// drift is in units per second, y downwards.
        public ReelPattern(VisualElement parent, int sides, float turn, Vector2 drift)
        {
            _drift = drift;
            _shape = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = (turn + i * 360f / sides) * Mathf.Deg2Rad;
                _shape[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            _root = ReelKit.Box("Pattern", parent);
            _root.style.left = _root.style.top = 0f;
            _root.generateVisualContent += Draw;
        }

        public void Arrange(float width, float height)
        {
            // A cell to spare on every side, so sliding never shows an end.
            _size = new Vector2((Mathf.Ceil(width / Cell) + 2f) * Cell, (Mathf.Ceil(height / Cell) + 2f) * Cell);
            _root.style.width = _size.x;
            _root.style.height = _size.y;
            _root.MarkDirtyRepaint();
        }

        public void Idle(float alpha)
        {
            float now = Time.unscaledTime;
            ReelKit.Move(_root, Mathf.Repeat(_drift.x * now, Cell) - Cell, Mathf.Repeat(_drift.y * now, Cell) - Cell);
            _root.style.opacity = alpha;
        }

        private void Draw(MeshGenerationContext context)
        {
            Color ink = Color.white, none = ReelKit.Alpha(Color.white, 0f);
            int sides = _shape.Length;
            ReelMesh.Begin();
            for (float x = Cell * 0.5f; x < _size.x; x += Cell)
                for (float y = Cell * 0.5f; y < _size.y; y += Cell)
                {
                    // ponytail: one mesh of at most 65535 points; a box too large for it just draws fewer cells.
                    if (ReelMesh.Count + sides * 2 > ushort.MaxValue) break;
                    var at = new Vector2(x, y);
                    int first = ReelMesh.Count;
                    foreach (Vector2 corner in _shape)
                    {
                        ReelMesh.Point(at + corner * Radius, ink);
                        ReelMesh.Point(at + corner * (Radius + Rim), none);
                    }
                    for (int i = 0; i < sides; i++)
                    {
                        int a = first + i * 2, b = first + (i + 1) % sides * 2;
                        if (i > 0 && i < sides - 1) ReelMesh.Triangle(first, a, b);
                        ReelMesh.Triangle(a, a + 1, b + 1);
                        ReelMesh.Triangle(b + 1, b, a);
                    }
                }
            ReelMesh.End(context);
        }
    }

    /// A card that fills with the page's colour under the pointer.
    public sealed class ReelTile
    {
        private readonly ReelLook _look;
        private readonly VisualElement _body, _flood;
        private readonly ReelPattern _pattern;
        private readonly Label _name, _detail, _index;
        private float _hover, _nameRatio = float.NaN, _detailRatio = float.NaN;

        /// pattern makes one inside the card it is given.
        public ReelTile(VisualElement parent, ReelLook look, string title, string caption, string number, System.Func<VisualElement, ReelPattern> pattern = null)
        {
            _look = look;
            _body = ReelKit.Box("Tile " + title, parent);
            _body.style.overflow = Overflow.Hidden;
            ReelKit.Round(_body, 18f);
            // Rises from the card's foot: full size for good, scaled, so nothing is laid out again.
            _flood = ReelKit.Fill(ReelKit.Box("Flood", _body));
            _flood.style.transformOrigin = new TransformOrigin(Length.Percent(50f), Length.Percent(100f));
            _pattern = pattern?.Invoke(_body);
            _index = ReelKit.Text("Index", _body, number, TextAnchor.UpperLeft);
            _name = ReelKit.Text("Name", _body, title, TextAnchor.LowerLeft);
            _detail = ReelKit.Text("Detail", _body, caption, TextAnchor.LowerLeft);
            _detail.style.overflow = Overflow.Hidden;
            _detail.style.textOverflow = TextOverflow.Ellipsis;
        }

        /// The large text, for a number that counts up. The card stays fitted to the text it was made with.
        public string Title { set { if (_name.text != value) _name.text = value; } }

        public void Arrange(float x, float y, float width, float height, float nameSize, float detailSize)
        {
            ReelKit.Place(_body, x + width * 0.5f, y + height * 0.5f, width, height);
            _pattern?.Arrange(width, height);
            float pad = Mathf.Min(28f, height * 0.16f), inner = width - pad * 2f;
            // Too short for three lines: the number goes.
            _index.style.display = height >= 100f ? DisplayStyle.Flex : DisplayStyle.None;
            float big = ReelKit.Fit(_name, ref _nameRatio, Mathf.Min(nameSize, height * 0.3f), inner), nameHigh = big * 1.2f;
            float small = Mathf.Max(ReelKit.Fit(_detail, ref _detailRatio, detailSize, inner), Mathf.Min(13f, detailSize));
            float detailHigh = small * 1.3f;
            ReelKit.Set(_index, Mathf.Max(13f, detailSize * 0.9f), width * 0.5f, pad + 10f, inner, 20f);
            ReelKit.Set(_name, big, width * 0.5f, height - pad - detailHigh - nameHigh * 0.5f, inner, nameHigh);
            ReelKit.Set(_detail, small, width * 0.5f, height - pad - detailHigh * 0.5f, inner, detailHigh);
        }

        /// Comes to rest from in front of and below the page; u is eased already.
        public void Pose(float u, float alpha, float side)
        {
            float scale = 1f / Mathf.Lerp(0.42f, 1f, u);
            ReelKit.Move(_body, side * 90f * (1f - u), 260f * (1f - u) * scale);
            ReelKit.Size(_body, scale, scale);
            ReelKit.Turn(_body, side * 9f * (1f - u));
            _body.style.opacity = alpha;
        }

        public void Idle()
        {
            bool hovered = ReelKit.Over && _body.worldBound.Contains(ReelKit.Pointer);
            _hover = Mathf.Lerp(_hover, hovered ? 1f : 0f, ReelKit.Follow(9f));
            _pattern?.Idle(Mathf.Lerp(0.07f, 0.16f, _hover));
            _body.style.backgroundColor = _look.Surface;
            _flood.style.backgroundColor = _look.Button;
            ReelKit.Size(_flood, 1f, _hover);
            _index.style.color = Color.Lerp(_look.Accent, Color.white, _hover);
            _detail.style.color = ReelKit.Alpha(Color.white, Mathf.Lerp(0.6f, 0.95f, _hover));
        }
    }

    public sealed class ReelBand
    {
        public string Text;
        public Color Fill, Ink = Color.white;
        /// Units per second, left when negative; and how much of the page's height it takes next to the others.
        public float Speed = 40f, Weight = 1f;
        internal VisualElement Box;
        internal Label Label;
        internal float Step, Run, Ratio = float.NaN;
    }

    /// Slanted bands of running text that cover the page and run against each other.
    public sealed class ReelBands
    {
        private const string Separator = "   /   ";
        private const float Tilt = 7f, Gap = 0.018f;
        private readonly IList<ReelBand> _bands;
        private float _width, _entering;

        public ReelBands(VisualElement parent, IList<ReelBand> bands)
        {
            _bands = bands;
            foreach (ReelBand band in bands)
            {
                band.Text += Separator;
                band.Box = ReelKit.Box("Band", parent, band.Fill);
                ReelKit.Turn(band.Box, Tilt);
                band.Label = ReelKit.Text("Text", band.Box, ReelKit.Hard(band.Text), TextAnchor.MiddleLeft);
                band.Label.style.color = band.Ink;
            }
        }

        /// Between two heights of the page.
        public void Arrange(float width, float top, float bottom)
        {
            _width = width;
            float gap = (bottom - top) * Gap, room = bottom - top - gap * (_bands.Count - 1), all = _bands.Sum(b => b.Weight), y = top;
            foreach (ReelBand band in _bands)
            {
                float high = room * band.Weight / all;
                // One unit's width, measured between repeats so the trailing spaces count.
                if (float.IsNaN(band.Ratio))
                    band.Ratio = ReelKit.Measure(band.Label, ReelKit.Hard(band.Text + band.Text)) - ReelKit.Measure(band.Label, ReelKit.Hard(band.Text));
                band.Step = Mathf.Max(40f, band.Ratio * high * 0.6f);
                float wide = width * 1.25f;
                int copies = Mathf.Min(60, Mathf.CeilToInt(wide / band.Step) + 2);
                band.Label.text = ReelKit.Hard(string.Concat(Enumerable.Repeat(band.Text, copies)));
                ReelKit.Set(band.Label, high * 0.6f, band.Step * copies * 0.5f, high * 0.5f, band.Step * copies, high);
                ReelKit.Place(band.Box, width * 0.5f, y + high * 0.5f, wide, high);
                y += high + gap;
            }
        }

        public void Pose(float t)
        {
            _entering = 1f - ReelKit.OutExpo(ReelKit.Part(t, 0f, 1.6f));
            for (int i = 0; i < _bands.Count; i++)
                ReelKit.Move(_bands[i].Box, Mathf.Sign(_bands[i].Speed) * (1f - ReelKit.OutExpo(ReelKit.Part(t, i * 0.12f, 1.2f))) * _width * 1.5f, 0f);
        }

        public void Idle()
        {
            foreach (ReelBand band in _bands)
            {
                band.Run = Mathf.Repeat(band.Run + band.Speed * (1f + _entering * 14f) * Time.unscaledDeltaTime, band.Step);
                ReelKit.Move(band.Label, band.Run - band.Step, 0f);
            }
        }
    }
}
