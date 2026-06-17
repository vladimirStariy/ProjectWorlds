using System;

namespace Assets.Domain.Plugins
{
    public class MathFloat
    {
        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static float InverseLerp(float a, float b, float value)
        {
            if (a == b) return 0;
            return (value - a) / (b - a);
        }

        public static float Clamp01(float value)
        {
            return value < 0 ? 0 : (value > 1 ? 1 : value);
        }

        public static float RandomRange(float min, float max)
        {
            var random = new Random();
            return (float)(random.NextDouble() * (max - min) + min);
        }
    }
}
