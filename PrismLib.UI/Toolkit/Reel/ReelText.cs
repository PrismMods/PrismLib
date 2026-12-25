using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /// Text whose letters move on their own.
    public sealed class ReelLetters
    {
        public readonly List<Label> Items = new List<Label>();
        /// Each letter's centre, relative to the word's.
        public readonly List<float> Slots = new List<float>();
        public float Total { get; private set; }
        public float Size { get; private set; }
        private float[] _ratios;

        public ReelLetters(VisualElement parent, string value, bool bold = false)
        {
            // As the reader counts them: an emoji or a composed letter is several chars.
            TextElementEnumerator each = StringInfo.GetTextElementEnumerator(value);
            while (each.MoveNext())
            {
                Label letter = ReelKit.Text("Letter", parent, each.GetTextElement(), TextAnchor.MiddleCenter);
                if (bold) letter.style.unityFontStyleAndWeight = FontStyle.Bold;
                Items.Add(letter);
            }
        }

        /// Fits the word into the width.
        public float Arrange(float maxSize, float maxWidth, float tracking)
        {
            if (_ratios == null)
            {
                _ratios = Items.Select(letter => string.IsNullOrWhiteSpace(letter.text) ? 0.3f : ReelKit.Measure(letter, letter.text)).ToArray();
                // Their boxes never change again: only scaled and moved from here on.
                for (int i = 0; i < Items.Count; i++)
                    ReelKit.Place(Items[i], 0f, 0f, (_ratios[i] + 1f) * ReelKit.Ref, ReelKit.Ref * 1.4f);
            }
            float unit = _ratios.Sum() + tracking * Mathf.Max(0, Items.Count - 1);
            Size = unit * maxSize > maxWidth && unit > 0f ? maxWidth / unit : maxSize;
            Total = unit * Size;
            Slots.Clear();
            float x = -Total * 0.5f;
            for (int i = 0; i < Items.Count; i++)
            {
                float wide = _ratios[i] * Size;
                Slots.Add(x + wide * 0.5f);
                x += wide + Size * tracking;
            }
            return Size;
        }

        /// Letter i with its centre at (x, y) in its parent, scaled about it.
        public void Put(int i, float x, float y, float scale = 1f)
        {
            float drawn = scale * Size / ReelKit.Ref;
            ReelKit.Move(Items[i], x, y);
            ReelKit.Size(Items[i], drawn, drawn);
        }

        /// The letters come out of the foreground one after another.
        public void FlyIn(Vector2 center, float t, float start, float step)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                float u = ReelKit.Part(t, start + i * step, 1f);
                float scale = 1f / Mathf.Lerp(0.16f, 1f, ReelKit.OutExpo(u));
                float climb = 1f - ReelKit.OutExpo(u);
                Put(i, center.x + Slots[i] * Mathf.Lerp(1f, 1.5f, climb), center.y + climb * 70f * scale, scale);
                Items[i].style.opacity = ReelKit.OutExpo(ReelKit.Part(u, 0f, 0.6f));
            }
        }

        /// A colour that runs through the word.
        public void Wave(Color to)
        {
            for (int i = 0; i < Items.Count; i++)
                Items[i].style.color = Color.Lerp(Color.white, to, Mathf.Sin(Time.unscaledTime * 2f - i * 0.5f) * 0.5f + 0.5f);
        }
    }

    /// A headline rising out of its own baseline, with a rule drawn under it.
    public sealed class ReelHeading
    {
        private readonly VisualElement _clip, _line;
        private readonly Label _label, _index;
        private float _size, _ratio = float.NaN;

        public ReelHeading(VisualElement parent, ReelLook look, string title, string number)
        {
            _clip = ReelKit.Box("Heading", parent);
            _clip.style.overflow = Overflow.Hidden;
            _label = ReelKit.Text("Title", _clip, title, TextAnchor.MiddleLeft);
            _index = ReelKit.Text("Index", _clip, number, TextAnchor.MiddleRight);
            _index.style.color = look.Accent;
            _line = ReelKit.Box("Rule", parent, ReelKit.Alpha(Color.white, 0.16f));
            _line.style.transformOrigin = new TransformOrigin(0f, Length.Percent(50f));
        }

        /// Returns where the content below may start.
        public float Arrange(float x, float y, float width, float max)
        {
            _size = ReelKit.Fit(_label, ref _ratio, max, width * 0.8f);
            ReelKit.Set(_label, _size, width * 0.5f, _size * 0.675f, width, _size * 1.35f);
            ReelKit.Set(_index, _size * 0.28f, width * 0.5f, _size * 0.675f, width, _size * 1.35f);
            ReelKit.Place(_clip, x + width * 0.5f, y + _size * 0.675f, width, _size * 1.35f);
            ReelKit.Place(_line, x + width * 0.5f, y + _size * 1.35f + 10f, width, 2f);
            return y + _size * 1.35f + 10f;
        }

        public void Pose(float t)
        {
            float rise = ReelKit.OutExpo(ReelKit.Part(t, 0f, 0.9f));
            float shift = (1f - rise) * _size * 1.5f;
            ReelKit.Move(_label, 0f, shift);
            ReelKit.Move(_index, 0f, shift * 0.6f);
            _index.style.opacity = rise;
            ReelKit.Size(_line, ReelKit.OutExpo(ReelKit.Part(t, 0.1f, 1.1f)), 1f);
        }
    }
}
