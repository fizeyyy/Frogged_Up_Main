using UnityEngine;

namespace FrogGame
{
    public static class Easing
    {
        public static float OutCubic(float t) => 1 - Mathf.Pow(1 - t, 3);

        /// <summary>Overshoots slightly before settling.</summary>
        public static float OutBack(float t)
        {
            const float overshoot = 1.9f;
            float u = t - 1;
            return 1 + (overshoot + 1) * u * u * u + overshoot * u * u;
        }
    }
}
