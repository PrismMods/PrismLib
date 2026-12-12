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

            // A close caught halfway reopens from there, and the other way round.
            internal void Start(bool show)
            {
                _in = show;
                if (Root.panel == null || Facet.Anim.Speed <= 0f) { _t = show ? 1f : 0f; Draw(); End(); return; }
                Root.style.display = DisplayStyle.Flex;   // the surface hid it already
                _last = Time.unscaledTime;
                Draw();
                if (_item == null) _item = Root.schedule.Execute(Step).Every(0); else _item.Resume();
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
