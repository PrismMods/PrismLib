using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /// Shows a list of pages one at a time, over all of root, and turns them.
    public sealed class ReelStage
    {
        // Building the pages makes one long frame; the timeline must not skip through it.
        private const float MaxStep = 1f / 30f;
        private readonly VisualElement _root, _stage, _content;
        private readonly IList<ReelSection> _sections;
        private readonly ReelPager _pager;
        private readonly Action _read;
        private Vector2 _lastSize;
        // What was just built has no font to be measured with until the panel has styled it.
        private readonly int _builtFrame = Time.frameCount;

        /// Every page shows its end state at once.
        public bool Still;
        public int Page => _pager.Page;

        /// brisk: pages turn quickly and at one notch of the wheel, without leaning first, and thin marks stand for the dots.
        public ReelStage(VisualElement root, IList<ReelSection> sections, bool brisk = false)
        {
            _root = root;
            _sections = sections;
            _stage = ReelKit.Fill(ReelKit.Box("Reel", root));
            _stage.pickingMode = PickingMode.Position;   // the page under it stays out of reach
            _stage.style.overflow = Overflow.Hidden;
            // Turning a page moves this one, and with it everything on all pages.
            _content = new VisualElement { name = "Sections", pickingMode = PickingMode.Ignore, usageHints = UsageHints.GroupTransform };
            _content.style.position = Position.Absolute;
            _content.style.left = _content.style.top = 0f;
            _stage.Add(_content);
            foreach (ReelSection section in sections) section.Build(_content);
            _pager = new ReelPager(_stage, _content, sections.Count, brisk);
            _read = Read;
        }

        /// From the first page again, every page playing when it comes into view.
        public void Replay()
        {
            foreach (ReelSection section in _sections) section.Time = -1f;
            _pager.Jump(0);
        }

        /// Straight to a page, that many seconds into its animation; the end of it when left out.
        public void Jump(int page, float time = float.MaxValue)
        {
            _pager.Jump(page);
            ReelSection section = _sections[_pager.Page];
            section.Time = Mathf.Min(time, section.Length);
            if (section.Fitted != Vector2.zero) section.Pose(section.Time);
        }

        /// Once a frame while it shows.
        public void Tick()
        {
            if (Time.frameCount <= _builtFrame) return;
            Vector2 size = _root.layout.size;
            if (float.IsNaN(size.x) || size.x < 10f || size.y < 10f) return;
            _content.style.width = size.x;
            // The reel's own reads: a Prism window withholds input from everyone else.
            InputGate.Exempt(_read);
            // While the window is changing size only what is in view follows; the rest once it has settled.
            bool settled = size == _lastSize;
            _lastSize = size;
            ReelSection now = _sections[_pager.Page];
            _pager.Ready = Still || now.Time >= Mathf.Min(now.Hold, now.Length);
            _pager.Tick(size.y);
            float top = _pager.Position, bottom = top + size.y, dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            _stage.style.backgroundColor = Behind(top / size.y);
            for (int i = 0; i < _sections.Count; i++)
            {
                ReelSection section = _sections[i];
                section.Top = i * size.y;
                bool inView = section.Top < bottom && section.Top + size.y > top, moved = false;
                if (section.Fitted != size && (settled || inView)) { section.Fit(size); moved = true; }
                if (section.Fitted == Vector2.zero) continue;
                if (section.Root.style.top.value.value != section.Top) section.Root.style.top = section.Top;
                if (section.Time < 0f)
                {
                    if (Still || section.Top <= top + size.y * 0.5f && section.Top + size.y * 0.5f >= top) { section.Time = Still ? section.Length : 0f; moved = true; }
                }
                else if (section.Time < section.Length) { section.Time = Still ? section.Length : Mathf.Min(section.Length, section.Time + dt); moved = true; }
                if (moved) section.Pose(Mathf.Max(0f, section.Time));
                // Pages out of view do not move, so they cost nothing.
                if (moved || inView) section.Idle();
            }
        }

        // The colour behind everything runs from one page's to the next.
        private Color Behind(float position)
        {
            int page = Mathf.Clamp(Mathf.FloorToInt(position), 0, _sections.Count - 1), next = Mathf.Min(page + 1, _sections.Count - 1);
            return Color.Lerp(_sections[page].Look.Back, _sections[next].Look.Back, position - page);
        }

        private void Read()
        {
            Vector3 mouse = Input.mousePosition;
            ReelKit.Pointer = RuntimePanelUtils.ScreenToPanel(_stage.panel, new Vector2(mouse.x, Screen.height - mouse.y));
            VisualElement top = _stage.panel.Pick(ReelKit.Pointer);
            ReelKit.Over = top != null && (top == _stage || _stage.Contains(top));
            _pager.Read();
        }
    }

    /// Scrolls one whole page at a time. Scrolling leans on the page; enough weight tips it over to the next, less lets it fall back.
    internal sealed class ReelPager
    {
        // Weight of one wheel notch; a page tips at 1.
        private const float NotchWeight = 0.4f;
        // Dragging this share of the view weighs 1.
        private const float DragShare = 0.22f;
        // How far a page leans, in views, just before it tips; and at the ends, where it cannot.
        private const float Lean = 0.14f, EndLean = 0.05f;
        private const float HoldSeconds = 0.16f, TurnSeconds = 1.15f, BriskSeconds = 0.5f;
        // The rest of a wheel spin must not tip the next page too.
        private const float LockSeconds = 0.5f;
        private const float DotStep = 30f, DotsWidth = 26f;

        private readonly VisualElement _stage, _content, _holder;
        private readonly VisualElement[] _dots;
        private readonly float[] _tall, _alpha;
        private readonly int _count;
        // Null when not brisk.
        private readonly ReelWheel _wheel;
        private float _weight, _leaning, _lastPush, _from, _turn = 1f, _locked, _shown, _dragFrom, _view = 1f;
        private bool _dragging;

        internal int Page { get; private set; }
        internal float Position { get; private set; }
        // Until then the dots are hidden and no page turns.
        internal bool Ready;

        internal ReelPager(VisualElement stage, VisualElement content, int count, bool brisk)
        {
            if (brisk) _wheel = new ReelWheel();
            _stage = stage;
            _content = content;
            _count = count;
            _tall = new float[count];
            _alpha = new float[count];
            _dots = new VisualElement[count];
            _holder = ReelKit.Box("Dots", stage);
            _holder.style.right = 6f;
            _holder.style.width = DotsWidth;
            _holder.style.height = count * DotStep;
            _holder.style.opacity = 0f;
            if (count < 2) _holder.style.display = DisplayStyle.None;
            for (int i = 0; i < count; i++)
            {
                _dots[i] = ReelKit.Box("Dot", _holder, Color.white);
                _dots[i].style.left = brisk ? 12f : 11f;
                _dots[i].style.width = brisk ? 2f : 4f;
                if (!brisk) ReelKit.Round(_dots[i], 2f);
                _tall[i] = 8f;
                _alpha[i] = 0.3f;
            }
        }

        private void Go(int to)
        {
            to = Mathf.Clamp(to, 0, _count - 1);
            _weight = 0f;
            if (to == Page) return;
            _from = Position / Mathf.Max(1f, _stage.layout.height);
            Page = to;
            _turn = 0f;
            _leaning = 0f;
            _locked = Time.unscaledTime + LockSeconds;
        }

        internal void Jump(int to)
        {
            Page = Mathf.Clamp(to, 0, _count - 1);
            _from = Page;
            _turn = 1f;
            _weight = _leaning = 0f;
        }

        internal void Tick(float view)
        {
            _view = view;
            _shown = Mathf.MoveTowards(_shown, Ready || _shown > 0f ? 1f : 0f, Time.unscaledDeltaTime / (_wheel != null ? 0.3f : 0.8f));
            _holder.style.opacity = ReelKit.OutExpo(_shown);
            _holder.style.top = (view - _count * DotStep) * 0.5f;
            bool end = _weight < 0f && Page == 0 || _weight > 0f && Page == _count - 1;
            if (Mathf.Abs(_weight) >= 1f)
            {
                if (end) _weight = Mathf.Sign(_weight);
                else Go(Page + (int)Mathf.Sign(_weight));
            }
            if (!_dragging && Time.unscaledTime - _lastPush > HoldSeconds) _weight = Mathf.Lerp(_weight, 0f, ReelKit.Follow(9f));
            _leaning = Mathf.Lerp(_leaning, _weight * (end ? EndLean : Lean), ReelKit.Follow(16f));
            _turn = Mathf.Min(1f, _turn + Time.unscaledDeltaTime / (_wheel != null ? BriskSeconds : TurnSeconds));
            Position = (Mathf.Lerp(_from, Page, ReelKit.OutExpo(_turn)) + _leaning) * view;
            ReelKit.Move(_content, 0f, -Position);
            for (int i = 0; i < _count; i++)
            {
                _tall[i] = Mathf.Lerp(_tall[i], i == Page ? 24f : 8f, ReelKit.Follow(_wheel != null ? 22f : 10f));
                _alpha[i] = Mathf.Lerp(_alpha[i], i == Page ? 0.95f : 0.3f, ReelKit.Follow(_wheel != null ? 22f : 10f));
                _dots[i].style.height = _tall[i];
                _dots[i].style.top = i * DotStep + (DotStep - _tall[i]) * 0.5f;
                _dots[i].style.backgroundColor = ReelKit.Alpha(Color.white, _alpha[i]);
            }
        }

        /// The wheel, a right drag, the dots and the arrow keys.
        internal void Read()
        {
            // One page alone has nowhere to turn: the wheel and the keys are its own.
            if (!Ready || _count < 2) return;
            // In a text field on a page they are the field's.
            bool typing = Ui.TextFocused;
            if (!typing && (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.PageDown))) { Go(Page + 1); return; }
            if (!typing && (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.PageUp))) { Go(Page - 1); return; }
            Vector2 pointer = _holder.WorldToLocal(ReelKit.Pointer);
            if (ReelKit.Over && Input.GetMouseButtonDown(0) && pointer.x >= 0f && pointer.x <= DotsWidth && pointer.y >= 0f && pointer.y < _count * DotStep)
            {
                Go((int)(pointer.y / DotStep));
                return;
            }
            if (!_dragging && Input.GetMouseButtonDown(1) && ReelKit.Over) { _dragging = true; _dragFrom = pointer.y; }
            if (_dragging && !Input.GetMouseButton(1)) _dragging = false;
            if (_wheel != null && !_dragging)
            {
                int way = ReelKit.Over ? _wheel.Push(Input.mouseScrollDelta.y, Time.unscaledTime) : 0;
                // A nudge where there is no page that way.
                if (way != 0 && Page + way == Mathf.Clamp(Page + way, 0, _count - 1)) Go(Page + way); else if (way != 0) _leaning = way * 0.02f;
                return;
            }
            if (Time.unscaledTime < _locked) { _dragFrom = pointer.y; return; }
            if (_dragging)
            {
                // Dragging up pulls the next page in.
                _weight = (_dragFrom - pointer.y) / (_view * DragShare);
                return;
            }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) <= 0.0001f || !ReelKit.Over) return;
            // Turning back drops what was built up the other way.
            if (_weight * wheel > 0f) _weight = 0f;
            _weight -= wheel * NotchWeight;
            _lastPush = Time.unscaledTime;
        }
    }
}
