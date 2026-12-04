
namespace Game.Utility
{
    public static class CurveTable
    {
        public static float Sample(float[] curve, float t)
        {
            if (curve == null || curve.Length == 0)
            {
                return t;
            }
            if (curve.Length == 1)
            {
                return curve[0];
            }

            if (t <= 0f)
            {
                return curve[0];
            }
            if (t >= 1f)
            {
                return curve[curve.Length - 1];
            }

            var span = t * (curve.Length - 1);
            var index = (int)span;
            if (index >= curve.Length - 1)
            {
                return curve[curve.Length - 1];
            }
            var frac = span - index;
            return curve[index] + (curve[index + 1] - curve[index]) * frac;
        }

        public static float Lerp(float[] curve, float from, float to, float t)
        {
            return from + (to - from) * Sample(curve, t);
        }

        public static float Clamp01(float t)
        {
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }

        public static float Progress(float elapsed, float duration)
        {
            if (duration <= 0f)
            {
                return 1f;
            }
            return Clamp01(elapsed / duration);
        }

        public static float EaseOutCubic(float t)
        {
            var u = 1f - Clamp01(t);
            return 1f - u * u * u;
        }
    }
}
