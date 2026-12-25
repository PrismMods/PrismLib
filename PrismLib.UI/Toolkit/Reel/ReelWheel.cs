using System;

namespace PrismLib.UI.Toolkit
{
    /// Turns a page at the first real push of the wheel or the trackpad, once for each push. What a trackpad goes on sending by
    /// itself only fades, so it turns nothing more; a wheel clicked again, a second swipe or one the other way does.
    /// Kept free of Unity: tested in Stats.Tests.
    internal sealed class ReelWheel
    {
        // Seconds: a new push after that much quiet; notches this far apart still add up; no second page before.
        private const float Quiet = 0.15f, Patience = 0.6f, Lock = 0.2f;
        // A Mac sends a tenth for a slow notch. On its own that weighs a third of a page; a trackpad's come frame by frame.
        private const float Notch = 0.34f, Apart = 0.05f;
        private float _weight, _trail, _last = float.MinValue, _turned = float.MinValue;
        private int _way;

        /// The wheel's movement this frame, up is positive: 1 for the next page, -1 for the one before, 0 to stay.
        internal int Push(float wheel, float now)
        {
            float push = Math.Abs(wheel), gap = now - _last;
            if (push < 0.0001f) return 0;
            int way = wheel > 0f ? -1 : 1;
            float trail = _trail * (float)Math.Exp(-10f * gap);
            bool again = gap >= Quiet || push > trail * 1.6f + 0.2f;
            _last = now;
            _trail = Math.Max(push, trail);
            if (_way == way && (now - _turned < Lock || !again)) return 0;
            if (_way != 0 || _weight * way < 0f || gap > Patience) _weight = 0f;
            _way = 0;
            _weight += way * (gap >= Apart ? Math.Max(Notch, push) : push);
            if (Math.Abs(_weight) < 1f) return 0;
            _way = way;
            _turned = now;
            return way;
        }
    }
}
