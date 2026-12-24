using UnityEngine;

namespace FrogGame
{
    /// <summary>How a flung frog moves. Shared by the real flight and the aiming line, so the line never lies.</summary>
    public static class FrogFlight
    {
        public const float Gravity = 20f;
        private const float WallMargin = 0.5f;
        /// <summary>Height above the bottom of the play area at which a falling frog lands.</summary>
        private const float LandingHeight = 2.7f;

        /// <summary>Speed that carries a frog from the dock to the top of the screen.</summary>
        public static float LaunchSpeed(Rect area) => Mathf.Sqrt(2 * Gravity * Mathf.Max(4, area.height * 0.95f));

        /// <summary>Keeps a launch from going sideways or down.</summary>
        public static Vector2 ClampDirection(Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (angle < -90) angle += 360;
            angle = Mathf.Clamp(angle, 25, 155) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        /// <summary>Moves one short step and bounces off the sides and the top. Returns true when the frog bounced.</summary>
        public static bool Step(ref Vector2 position, ref Vector2 velocity, Rect area, float dt)
        {
            velocity.y -= Gravity * dt;
            position += velocity * dt;
            bool bounced = false;
            float left = area.xMin + WallMargin, right = area.xMax - WallMargin, top = area.yMax - WallMargin;
            if (position.x < left || position.x > right)
            {
                velocity.x = Mathf.Abs(velocity.x) * (position.x < left ? 1 : -1);
                position.x = Mathf.Clamp(position.x, left, right);
                bounced = true;
            }
            if (position.y > top && velocity.y > 0)
            {
                position.y = top;
                velocity.y *= -0.5f;
                bounced = true;
            }
            return bounced;
        }

        public static bool HasLanded(Vector2 position, Vector2 velocity, Rect area) =>
            velocity.y < 0 && position.y < area.yMin + LandingHeight;
    }
}
