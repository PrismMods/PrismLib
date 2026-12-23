using UnityEngine;
using UnityEngine.UIElements;

namespace PrismLib.UI.Toolkit
{
    /* Celestine's motion and its hover note, for a window on its own surface: it rises into place as it fades in and
       sinks back as it goes, a page slides in from the side of the rail it lies on, and a row's tooltip (which a runtime
       panel never shows) stands in a small card by the pointer. Lengths are Celestine's at the standard speed. */
    internal static class SuiteMotion
    {
        private const float In = 0.22f, Out = 0.16f, Rise = 0.04f;
        private const int PageMs = 150, TipDelay = 350;

        internal static void Attach(Facet.Surface surface, VisualElement window)
        {
            if (surface == null || surface.Root == null || window == null) return;
            var m = Facet.Data.Get<Mover>(surface.Root);
            m.Surface = surface; m.Root = surface.Root; m.Window = window;
            surface.Hidden += () => m.Start(false);
            new Tips(surface, window);
        }

        /// Call as the surface is shown.
        internal static void Open(Facet.Surface surface)
        {
            if (surface == null || surface.Root == null) return;
            var m = Facet.Data.Get<Mover>(surface.Root);
            if (m.Surface != null) m.Start(true);
        }

        /// The window on `from`, just hidden, turns into the one on `to`, just shown: one frame that grows or shrinks from the
        /// first one's place to the second's, its contents changing over on the way.
        internal static void Morph(Facet.Surface from, Facet.Window a, Facet.Surface to, Facet.Window b)
        {
            if (from == null || to == null || a == null || b == null || from.Root == null || to.Root == null) return;
            if (from.Root.panel == null || to.Root.panel == null || Facet.Anim.Speed <= 0f) return;
            new Change(Facet.Data.Get<Mover>(from.Root), a, Facet.Data.Get<Mover>(to.Root), b);
        }

        /// The page `p` was built into, from below (1) or above (-1). Its scroll view moves: the content's own translate
        /// is the scroll offset.
        internal static void Page(VisualElement p, float from)
        {
            VisualElement e = p.GetFirstAncestorOfType<ScrollView>() ?? p;
            int ms = Mathf.RoundToInt(PageMs * Facet.Anim.Speed);
            if (ms <= 0 || e.panel == null) return;
            System.Action<VisualElement, float> at = (x, t) =>
            {
                float k = Facet.Anim.Ease(t);
                x.style.opacity = k;
                x.style.translate = new Translate(0f, from * 8f * (1f - k), 0f);
            };
            at(e, 0f);
            e.experimental.animation.Start(0f, 1f, ms, at);
        }

        private sealed class Mover
        {
            internal Facet.Surface Surface;
            internal VisualElement Root, Window;
            private IVisualElementScheduledItem _item;
            private float _t, _last;   // how far in it is, 0..1
            private bool _in;
            internal Change Change;

            // A close caught halfway reopens from there, and the other way round.
            internal void Start(bool show)
            {
                if (Change != null) Change.End();
                _in = show;
                if (Root.panel == null || Facet.Anim.Speed <= 0f) { _t = show ? 1f : 0f; Draw(); End(); return; }
                Root.style.display = DisplayStyle.Flex;   // the surface hid it already
                _last = Time.unscaledTime;
                Draw();
                if (_item == null) _item = Root.schedule.Execute(Step).Every(0); else _item.Resume();
            }

            // At rest, as drawn when its motion is over, but still on the panel.
            internal void Halt()
            {
                if (Change != null) Change.End();
                if (_item != null) _item.Pause();
                _t = Surface.Visible ? 1f : 0f;
                Root.style.opacity = 1f;
                Root.style.display = DisplayStyle.Flex;
                Window.style.translate = new Translate(0f, 0f, 0f);
            }

            private void Step(TimerState _)
            {
                float now = Time.unscaledTime, d = Mathf.Min(now - _last, 0.05f);   // a window's first frame is a long one
                _last = now;
                _t = Mathf.MoveTowards(_t, _in ? 1f : 0f, d / ((_in ? In : Out) * Mathf.Max(0.01f, Facet.Anim.Speed)));
                Draw();
                if (_t != (_in ? 1f : 0f) && (_in || !Surface.Visible)) return;   // shown again without Open: shown at once
                _item.Pause();
                End();
            }

            // Fast at first and settling at the end, both ways.
            private void Draw()
            {
                float k = _in ? Facet.Anim.Ease(_t) : _t * _t * _t, h = Root.resolvedStyle.height;
                Root.style.opacity = k;
                Window.style.translate = new Translate(0f, float.IsNaN(h) ? 0f : (1f - k) * h * Rise, 0f);
            }

            private void End()
            {
                if (!_in && !Surface.Visible) Root.style.display = DisplayStyle.None;
                _t = _in ? 1f : 0f;
                Root.style.opacity = 1f;
                Window.style.translate = new Translate(0f, 0f, 0f);
            }
        }

        private sealed class Change
        {
            private const float Length = 0.26f;
            private readonly Mover _a, _b;
            private readonly Facet.Window _from, _to;
            private readonly IVisualElementScheduledItem _item;
            private int _frames;
            private float _t, _last;
            private bool _held;

            internal Change(Mover a, Facet.Window from, Mover b, Facet.Window to)
            {
                a.Halt(); b.Halt();
                _a = a; _b = b; _from = from; _to = to;
                a.Change = b.Change = this;
                b.Root.style.opacity = 0f;
                _item = b.Root.schedule.Execute(Step).Every(0);
            }

            private void Step(TimerState _)
            {
                float now = Time.unscaledTime;
                if (!_held)
                {
                    // The window to come is laid out at its full size first, unseen; a first show also places it then.
                    if (++_frames < 3 || (!(_to.Body.layout.width > 0f) && _frames < 10)) return;
                    Hold(_from.Body); Hold(_to.Body);
                    _held = true;
                    _last = now;
                }
                _t = Mathf.Min(1f, _t + Mathf.Min(now - _last, 0.05f) / (Length * Mathf.Max(0.01f, Facet.Anim.Speed)));
                _last = now;
                if (_t >= 1f) { End(); return; }
                float k = Facet.Anim.Ease(_t);
                Rect f = _from.Rect, g = _to.Rect;
                var r = new Rect(Vector2.Lerp(f.position, g.position, k), Vector2.Lerp(f.size, g.size, k));
                Put(_from, r); Put(_to, r);
                // The headers are the same one, so they cross at once; one body goes before the other comes.
                _b.Root.style.opacity = Mathf.Clamp01(_t * 4f);
                _from.Body.style.opacity = _from.Footer.style.opacity = 1f - Mathf.Clamp01(_t * 4f);
                _to.Body.style.opacity = _to.Footer.style.opacity = Mathf.Clamp01((_t - 0.2f) * 2.5f);
            }

            internal void End()
            {
                _item.Pause();
                _a.Change = _b.Change = null;
                Free(_from); Free(_to);
                _b.Root.style.opacity = 1f;
                foreach (var m in new[] { _a, _b }) if (!m.Surface.Visible) m.Root.style.display = DisplayStyle.None;
            }

            // Contents keep the size they have at rest, so the frame uncovers them and no page is laid out anew each step.
            private static void Hold(VisualElement body)
            {
                var size = body.layout.size;
                body.style.width = size.x; body.style.height = size.y;
                body.style.flexGrow = 0f; body.style.flexShrink = 0f;
            }

            private static void Free(Facet.Window w)
            {
                var s = w.Body.style;
                s.width = StyleKeyword.Null; s.height = StyleKeyword.Null;
                s.flexGrow = 1f; s.flexShrink = 1f;
                s.opacity = 1f; w.Footer.style.opacity = 1f;
                Put(w, w.Rect);
            }

            // As Window.Apply places it, storing nothing.
            private static void Put(Facet.Window w, Rect r)
            {
                var s = w.Root.style;
                s.left = r.x; s.top = r.y;
                s.width = r.width / w.Scale; s.height = r.height / w.Scale;
            }
        }

        private sealed class Tips
        {
            private readonly VisualElement _root, _window;
            private VisualElement _over;
            private Vector2 _at;
            private Label _card;
            private readonly IVisualElementScheduledItem _wait;

            internal Tips(Facet.Surface surface, VisualElement window)
            {
                _root = surface.Root; _window = window;
                _wait = _root.schedule.Execute(Show);
                _wait.Pause();
                _root.RegisterCallback<PointerMoveEvent>(e => { _at = e.position; Over(e.target as VisualElement); }, TrickleDown.TrickleDown);
                _root.RegisterCallback<PointerDownEvent>(_ => Drop(), TrickleDown.TrickleDown);
                _root.RegisterCallback<WheelEvent>(_ => Drop(), TrickleDown.TrickleDown);
                _root.RegisterCallback<PointerLeaveEvent>(_ => Over(null));
                surface.Hidden += () => Over(null);
                // From the keyboard too: what takes the focus by Tab or the arrows shows its tip, at the element (the pointer
                // is elsewhere). A click's focus shows none: the pointer's own tip is already on its way.
                bool pointer = false;
                _root.RegisterCallback<PointerDownEvent>(_ => pointer = true, TrickleDown.TrickleDown);
                _root.RegisterCallback<KeyDownEvent>(_ => pointer = false, TrickleDown.TrickleDown);
                _root.RegisterCallback<NavigationMoveEvent>(_ => pointer = false, TrickleDown.TrickleDown);
                _root.RegisterCallback<FocusInEvent>(e =>
                {
                    if (pointer || !(e.target is VisualElement to)) return;
                    _at = to.worldBound.center;   // inside it: the card goes once its place is no longer over its row
                    Over(to);
                }, TrickleDown.TrickleDown);
                _root.RegisterCallback<FocusOutEvent>(_ => { if (!pointer) Over(null); }, TrickleDown.TrickleDown);
            }

            private void Over(VisualElement e)
            {
                while (e != null && string.IsNullOrEmpty(e.tooltip)) e = e.parent;
                if (e == _over) return;
                Drop();
                _over = e;
                if (e != null) _wait.ExecuteLater(TipDelay);
            }

            // Stays down until the pointer is over something else.
            private void Drop()
            {
                _wait.Pause();
                if (_card != null) _card.style.display = DisplayStyle.None;
            }

            private void Show()
            {
                if (_over == null || _over.panel == null || string.IsNullOrEmpty(_over.tooltip)) return;
                if (_card == null)
                {
                    _card = new Label { name = "suite-tip", pickingMode = PickingMode.Ignore };
                    _card.style.position = Position.Absolute;
                    _card.style.whiteSpace = WhiteSpace.Normal;
                    _root.Add(_card);
                    _card.RegisterCallback<GeometryChangedEvent>(_ => Place());
                    // Its row can go without the pointer moving: a page change, a folded section.
                    _card.schedule.Execute(() => { if (_over != null && !(_over.panel != null && _over.worldBound.Contains(_at))) Over(null); }).Every(100);
                }
                var t = Facet.Theme.For(_window);
                float s = _window.resolvedStyle.scale.value.x;
                _card.style.backgroundColor = t[Facet.Role.RowAlt];
                _card.style.color = t[Facet.Role.Text];
                _card.style.fontSize = t.Sizes.Small * s;
                _card.style.maxWidth = 320f * s;
                _card.style.paddingLeft = _card.style.paddingRight = 10f * s;
                _card.style.paddingTop = _card.style.paddingBottom = 6f * s;
                Facet.Ui.SetRadius(_card, t.Sizes.Radius * s);
                Facet.Ui.SetBorderWidth(_card, 1f);
                Color edge = t[Facet.Role.Line];
                _card.style.borderLeftColor = edge; _card.style.borderRightColor = edge; _card.style.borderTopColor = edge; _card.style.borderBottomColor = edge;
                _card.text = _over.tooltip.Replace("\n", " ");   // lines broken by hand for an older panel
                _card.BringToFront();
                Place();
                Facet.Anim.FadeIn(_card, Facet.Anim.Fast);
            }

            private void Place()
            {
                float w = _card.layout.width, h = _card.layout.height, pw = _root.layout.width, ph = _root.layout.height;
                if (float.IsNaN(w) || float.IsNaN(pw)) return;
                float s = _window.resolvedStyle.scale.value.x, y = _at.y + 20f * s;
                if (y + h > ph - 4f) y = _at.y - h - 8f * s;
                _card.style.left = Mathf.Max(4f, Mathf.Min(_at.x + 14f * s, pw - w - 4f));
                _card.style.top = y;
            }
        }
    }
}
