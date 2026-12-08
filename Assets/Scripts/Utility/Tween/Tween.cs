using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Utility
{
    public enum LoopType
    {
        Restart,
        Yoyo
    }

    public class TweenHandle
    {
        private float _time;

        private bool _linkWasSet;

        public float Duration;

        public float Delay;

        public EaseType Ease = EaseType.Linear;

        public bool UnscaledTime = true;

        public Action<float> OnUpdate;

        public Action OnComplete;

        public UnityEngine.Object Link;

        public bool Continuous;

        private int LoopCount = 1;

        private int LoopIndex;

        private LoopType Loop = LoopType.Restart;

        public bool Done { get; private set; }

        public TweenHandle SetEase(EaseType ease)
        {
            Ease = ease;
            return this;
        }

        public TweenHandle SetDelay(float seconds)
        {
            Delay = Mathf.Max(0f, seconds);
            return this;
        }

        public TweenHandle SetLink(UnityEngine.Object link)
        {
            Link = link;
            _linkWasSet = true;
            return this;
        }

        // 기본은 실제 시간이다. 느려진 시간(Time.timeScale)을 따라가게 한다
        public TweenHandle SetScaled()
        {
            UnscaledTime = false;
            return this;
        }

        public TweenHandle SetOnComplete(Action onComplete)
        {
            OnComplete = onComplete;
            return this;
        }

        public void Kill(bool complete = false)
        {
            if (Done)
            {
                return;
            }
            Done = true;
            if (complete == false || Continuous)
            {
                return;
            }
            OnUpdate?.Invoke(1f);
            OnComplete?.Invoke();
        }

        public bool IsLinkDead()
        {
            return _linkWasSet && Link == null;
        }

        public void Tick(float dt)
        {
            if (Done)
            {
                return;
            }

            if (Delay > 0f)
            {
                Delay -= dt;
                if (Delay > 0f)
                {
                    return;
                }
                dt = -Delay;
                Delay = 0f;
            }

            _time += dt;

            if (Continuous)
            {
                OnUpdate?.Invoke(_time);
                return;
            }

            var raw = Duration <= 0f ? 1f : Mathf.Clamp01(_time / Duration);
            var shaped = Loop == LoopType.Yoyo && (LoopIndex & 1) == 1 ? 1f - raw : raw;
            OnUpdate?.Invoke(Tween.Ease(shaped, Ease));

            if (raw < 1f)
            {
                return;
            }

            LoopIndex++;
            if (LoopCount < 0 || LoopIndex < LoopCount)
            {
                _time = 0f;
                return;
            }

            Done = true;
            OnComplete?.Invoke();
        }
    }

    public static class Tween
    {
        public static TweenHandle Play(float duration, Action<float> onUpdate)
        {
            var handle = new TweenHandle { Duration = Mathf.Max(0f, duration), OnUpdate = onUpdate };
            TweenManager.Instance.Add(handle);
            return handle;
        }

        public static TweenHandle Value(float from, float to, float duration, Action<float> onUpdate)
        {
            return Play(duration, t => onUpdate(Mathf.LerpUnclamped(from, to, t)));
        }

        public static TweenHandle Color(Color from, Color to, float duration, Action<Color> onUpdate)
        {
            return Play(duration, t => onUpdate(UnityEngine.Color.LerpUnclamped(from, to, t)));
        }

        public static TweenHandle Loop(Action<float> onElapsed)
        {
            var handle = new TweenHandle { Continuous = true, OnUpdate = onElapsed };
            TweenManager.Instance.Add(handle);
            return handle;
        }

        public static TweenHandle Delay(float seconds, Action done)
        {
            return Play(seconds, null).SetOnComplete(done);
        }

        public static TweenHandle Fade(Graphic graphic, float to, float duration)
        {
            var from = graphic.color.a;
            return Play(duration, t =>
            {
                var color = graphic.color;
                color.a = Mathf.LerpUnclamped(from, to, t);
                graphic.color = color;
            }).SetLink(graphic);
        }

        public static TweenHandle Fade(CanvasGroup group, float to, float duration)
        {
            var from = group.alpha;
            return Play(duration, t => group.alpha = Mathf.LerpUnclamped(from, to, t)).SetLink(group);
        }

        public static TweenHandle Tint(Graphic graphic, Color to, float duration)
        {
            return Color(graphic.color, to, duration, value => graphic.color = value).SetLink(graphic);
        }

        public static TweenHandle Move(RectTransform rect, Vector2 to, float duration)
        {
            var from = rect.anchoredPosition;
            return Play(duration, t => rect.anchoredPosition = Vector2.LerpUnclamped(from, to, t))
                .SetLink(rect);
        }

        public static TweenHandle Scale(RectTransform rect, float to, float duration)
        {
            var from = rect.localScale.x;
            return Play(duration, t =>
            {
                var scale = Mathf.LerpUnclamped(from, to, t);
                rect.localScale = new Vector3(scale, scale, 1f);
            }).SetLink(rect);
        }

        public static TweenHandle Spin(RectTransform rect, float degreesPerSecond)
        {
            var start = rect.localEulerAngles.z;
            return Loop(elapsed => rect.localEulerAngles =
                    new Vector3(0f, 0f, Mathf.Repeat(start + degreesPerSecond * elapsed, 360f)))
                .SetLink(rect);
        }

        public static TweenHandle Pulse(Graphic graphic, RectTransform rect, float cycleSeconds,
            float minAlpha, float maxAlpha, float minScale, float maxScale)
        {
            var fades = graphic != null && Mathf.Approximately(minAlpha, maxAlpha) == false;
            var scales = rect != null && Mathf.Approximately(minScale, maxScale) == false;

            return Loop(elapsed =>
            {
                var t = Mathf.PingPong(elapsed / cycleSeconds * 2f, 1f);
                t = t * t * (3f - 2f * t);

                if (fades)
                {
                    var color = graphic.color;
                    color.a = Mathf.Lerp(minAlpha, maxAlpha, t);
                    graphic.color = color;
                }
                if (scales)
                {
                    var value = Mathf.Lerp(minScale, maxScale, t);
                    rect.localScale = new Vector3(value, value, 1f);
                }
            }).SetLink(graphic != null ? (UnityEngine.Object)graphic : rect);
        }

        public static TweenHandle Blink(Graphic graphic, float period, float duty,
            float onAlpha, float offAlpha)
        {
            return Loop(elapsed =>
            {
                var target = Mathf.Repeat(elapsed, period) < period * duty ? onAlpha : offAlpha;
                var color = graphic.color;
                if (Mathf.Approximately(color.a, target))
                {
                    return;
                }
                color.a = target;
                graphic.color = color;
            }).SetLink(graphic);
        }

        public static TweenHandle Drift(RectTransform rect, Vector2 origin, Vector2 unitsPerSecond,
            Vector2 range, bool pingPong, Vector2 startOffset)
        {
            return Loop(elapsed =>
            {
                var travel = startOffset + unitsPerSecond * elapsed;
                rect.anchoredPosition = origin + new Vector2(
                    Wrap(travel.x, range.x, pingPong),
                    Wrap(travel.y, range.y, pingPong));
            }).SetLink(rect);
        }

        public static void Kill(UnityEngine.Object link, bool complete = false)
        {
            TweenManager.KillLinked(link, complete);
        }

        public static float Ease(float t, EaseType ease)
        {
            switch (ease)
            {
                case EaseType.InQuad:
                    return t * t;
                case EaseType.OutQuad:
                    return 1f - (1f - t) * (1f - t);
                case EaseType.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case EaseType.OutCubic:
                    return 1f - Mathf.Pow(1f - t, 3f);
                case EaseType.InOutCubic:
                    return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case EaseType.OutCardFlip:

                    return 1f - Mathf.Pow(1f - t, 2.2f);
                case EaseType.Ease:
                    return CubicBezier(0.25f, 0.1f, 0.25f, 1f, t);
                case EaseType.EaseIn:
                    return CubicBezier(0.42f, 0f, 1f, 1f, t);
                case EaseType.EaseOut:
                    return CubicBezier(0f, 0f, 0.58f, 1f, t);
                case EaseType.EaseInOut:
                    return CubicBezier(0.42f, 0f, 0.58f, 1f, t);
                case EaseType.Standard:
                    return CubicBezier(0.4f, 0f, 0.2f, 1f, t);
                case EaseType.Glide:
                    return CubicBezier(0.34f, 0.12f, 0.2f, 1f, t);
                case EaseType.InOutSine:
                    return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                case EaseType.OutBack:
                    return 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);
                case EaseType.Step:
                    return t >= 1f ? 1f : 0f;
                default:
                    return t;
            }
        }

        public static float CubicBezier(float x1, float y1, float x2, float y2, float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            return Bezier(y1, y2, SolveForX(x1, x2, t));
        }

        private static float Wrap(float value, float range, bool pingPong)
        {
            if (range <= 0f)
            {
                return value;
            }
            if (pingPong)
            {
                return Mathf.PingPong(value + range * 0.5f, range) - range * 0.5f;
            }
            return Mathf.Repeat(value + range * 0.5f, range) - range * 0.5f;
        }

        private static float Bezier(float p1, float p2, float u)
        {
            var v = 1f - u;
            return 3f * v * v * u * p1 + 3f * v * u * u * p2 + u * u * u;
        }

        private static float Slope(float p1, float p2, float u)
        {
            var v = 1f - u;
            return 3f * v * v * p1 + 6f * v * u * (p2 - p1) + 3f * u * u * (1f - p2);
        }

        private static float SolveForX(float x1, float x2, float t)
        {
            var u = t;
            for(int i = 0; i < 4; ++i)
            {
                var slope = Slope(x1, x2, u);
                if (Mathf.Abs(slope) < 1e-5f)
                {
                    break;
                }
                u -= (Bezier(x1, x2, u) - t) / slope;
                u = Mathf.Clamp01(u);
            }

            var low = 0f;
            var high = 1f;
            for(int i = 0; i < 12 && Mathf.Abs(Bezier(x1, x2, u) - t) > 1e-4f; ++i)
            {
                if (Bezier(x1, x2, u) < t)
                {
                    low = u;
                }
                else
                {
                    high = u;
                }
                u = (low + high) * 0.5f;
            }
            return u;
        }
    }
}
