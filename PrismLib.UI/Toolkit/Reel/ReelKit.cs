using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* A full-screen reel: pages one view high whose parts fly in, first drawn for Quartz's credits
       (its UI/FacetUi/CreditsReel). A mod derives its pages from ReelSection, hands them to a ReelStage
       and calls ReelStage.Tick every frame. Colours come from the ReelLook of each page. */
    public sealed class ReelLook
    {
        /// Accent: small print and marks. Bright: its light side. Face and Button: filled areas. Surface: cards. Back: behind everything.
        public Color Accent, Bright, Face, Button, Surface, Back;
    }

    /// Eases on 0..1 time, boxes placed from their parent's top-left corner with y growing downwards, and text sized from one measurement.
    public static class ReelKit
    {
        /// Every text is laid out at this size for good and only scaled to its real one: font sizes and boxes go in whole
        /// steps, which shows as a jerk while the window changes size.
        public const float Ref = 100f;

        /// The pointer in panel coordinates, and whether the reel is what lies under it; set by the stage before it moves its pages.
        public static Vector2 Pointer;
        public static bool Over;

        private const int GlowRadius = 128;
        private static Texture2D _glow;

        /// A soft white dot.
        public static Texture2D Glow
        {
            get
            {
                if (_glow != null) return _glow;
                const int size = GlowRadius * 2;
                const float middle = GlowRadius - 0.5f;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float fade = 1f - Mathf.Clamp01(Mathf.Sqrt((x - middle) * (x - middle) + (y - middle) * (y - middle)) / GlowRadius);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(fade * fade * (3f - 2f * fade) * 255f));
                    }
                _glow = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                _glow.SetPixels32(pixels);
                _glow.Apply(false, true);
                return _glow;
            }
        }

        public static float Part(float t, float start, float length) => Mathf.Clamp01((t - start) / length);

        // Stretched to really start at 0 and end at 1; the plain curves jump the last thousandth.
        private const float ExpoRest = 1f / 1024f;
        public static float OutExpo(float u) => (1f - Mathf.Pow(2f, -10f * u)) / (1f - ExpoRest);
        public static float InExpo(float u) => (Mathf.Pow(2f, 10f * u - 10f) - ExpoRest) / (1f - ExpoRest);
        public static float InOutExpo(float u) => u <= 0f ? 0f : u >= 1f ? 1f
            : u < 0.5f ? Mathf.Pow(2f, 20f * u - 10f) * 0.5f
            : 1f - Mathf.Pow(2f, 10f - 20f * u) * 0.5f;

        public static Color Alpha(Color color, float alpha) { color.a = alpha; return color; }

        /// How far to go this frame towards a target, the same at any frame rate.
        public static float Follow(float rate) => 1f - Mathf.Exp(-rate * Time.unscaledDeltaTime);

        // Nearly everything here moves or changes colour in every frame. Without these Unity works out all its points again each
        // time; they can only be set before an element is on a panel.
        private const UsageHints Lively = UsageHints.DynamicTransform | UsageHints.DynamicColor;

        public static VisualElement Box(string name, VisualElement parent, Color? fill = null)
        {
            var e = new VisualElement { name = name, pickingMode = PickingMode.Ignore, usageHints = Lively };
            e.style.position = Position.Absolute;
            if (fill.HasValue) e.style.backgroundColor = fill.Value;
            parent.Add(e);
            return e;
        }

        public static T Fill<T>(T e) where T : VisualElement
        {
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0f;
            return e;
        }

        public static void Round(VisualElement e, float radius)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = radius;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }

        /// By its centre.
        public static void Place(VisualElement e, float centerX, float centerY, float width, float height)
        {
            e.style.left = centerX - width * 0.5f;
            e.style.top = centerY - height * 0.5f;
            e.style.width = width;
            e.style.height = height;
        }

        public static void Move(VisualElement e, float x, float y) => e.style.translate = new Translate(x, y);
        public static void Size(VisualElement e, float x, float y) => e.style.scale = new Scale(new Vector2(x, y));
        /// Clockwise, in degrees.
        public static void Turn(VisualElement e, float degrees) => e.style.rotate = new Rotate(degrees);

        public static VisualElement Picture(string name, VisualElement parent, Background image, Color tint)
        {
            VisualElement e = Box(name, parent);
            e.style.backgroundImage = image;
            e.style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));
            e.style.unityBackgroundImageTintColor = tint;
            return e;
        }

        public static Label Text(string name, VisualElement parent, string value, TextAnchor align)
        {
            var text = new Label(value) { name = name, pickingMode = PickingMode.Ignore, enableRichText = false, usageHints = Lively };
            text.style.position = Position.Absolute;
            text.style.fontSize = Ref;
            text.style.unityTextAlign = align;
            text.style.color = Color.white;
            text.style.whiteSpace = WhiteSpace.NoWrap;
            text.style.marginLeft = text.style.marginRight = text.style.marginTop = text.style.marginBottom = 0f;
            text.style.paddingLeft = text.style.paddingRight = text.style.paddingTop = text.style.paddingBottom = 0f;
            parent.Add(text);
            return text;
        }

        /// The width of value per unit of font size.
        public static float Measure(Label text, string value) =>
            text.MeasureTextSize(value, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x / Ref;

        /// Largest size up to max at which the text fits the width. ratio is the text's own, NaN until measured.
        public static float Fit(Label text, ref float ratio, float max, float width)
        {
            if (float.IsNaN(ratio)) ratio = Measure(text, text.text);
            float wide = ratio * max;
            return wide > width && wide > 1f ? max * width / wide : max;
        }

        /// Place for a text, at its font size.
        public static void Set(Label text, float size, float centerX, float centerY, float width, float height)
        {
            float scale = size / Ref;
            Place(text, centerX, centerY, width / scale, height / scale);
            Size(text, scale, scale);
        }

        /// Spaces a running line keeps: plain ones could be folded into one.
        public static string Hard(string value) => value.Replace(' ', '\u00A0');
    }

    /// The triangles one element draws in a frame. UI Toolkit shows a triangle wound clockwise on screen only, so each one is
    /// turned that way as it is added.
    public static class ReelMesh
    {
        private static readonly List<Vertex> _points = new List<Vertex>();
        private static readonly List<ushort> _order = new List<ushort>();

        public static int Count => _points.Count;

        public static void Begin() { _points.Clear(); _order.Clear(); }

        public static int Point(Vector2 at, Color tint)
        {
            _points.Add(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint });
            return _points.Count - 1;
        }

        public static void Triangle(int a, int b, int c)
        {
            Vector3 p = _points[a].position, q = _points[b].position, r = _points[c].position;
            if ((q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x) < 0f) { int swap = b; b = c; c = swap; }
            _order.Add((ushort)a);
            _order.Add((ushort)b);
            _order.Add((ushort)c);
        }

        public static void End(MeshGenerationContext context)
        {
            if (_order.Count == 0 || _points.Count > ushort.MaxValue) return;
            MeshWriteData mesh = context.Allocate(_points.Count, _order.Count);
            foreach (Vertex point in _points) mesh.SetNextVertex(point);
            foreach (ushort index in _order) mesh.SetNextIndex(index);
        }
    }

    /// One page, exactly one view high. Pose is a pure function of the page's own time, so skipping to the end is just another time.
    public abstract class ReelSection
    {
        internal float Time = -1f;
        internal float Top;
        internal Vector2 Fitted;

        public VisualElement Root { get; private set; }
        public ReelLook Look;
        protected float Width, Height;

        /// Seconds until everything is at rest.
        public abstract float Length { get; }
        /// Seconds before the player may turn away from this page.
        public virtual float Hold => 0f;

        internal void Build(VisualElement parent)
        {
            Root = ReelKit.Box(GetType().Name, parent);
            Root.style.overflow = Overflow.Hidden;
            Create();
        }

        internal void Fit(Vector2 size)
        {
            Fitted = size;
            Width = size.x;
            Height = size.y;
            Root.style.left = 0f;
            Root.style.top = Top;
            Root.style.width = size.x;
            Root.style.height = size.y;
            Arrange(size.x, size.y);
        }

        protected abstract void Create();
        /// Places everything at rest.
        protected abstract void Arrange(float width, float view);
        /// Everything as it is t seconds in, up to Length.
        public abstract void Pose(float t);
        /// What keeps moving while the page is in view.
        public virtual void Idle() { }

        protected static float Scale(float width, float view) => Mathf.Clamp(Mathf.Min(width / 1400f, view / 780f), 0.35f, 1.4f);
    }
}
