using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.Controls;

namespace FrogGame
{
    /// <summary>
    /// One finger drawn across the pond. Every bug it crosses takes one tap of damage. The finger must leave
    /// a bug before it can cut it again.
    /// </summary>
    public class SwordSwipe
    {
        /// <summary>World units per second below which a finger is resting, not slicing.</summary>
        private const float MinimumSpeed = 4f;

        private readonly TrailRenderer trail;
        private readonly HashSet<int> touching = new HashSet<int>();
        private readonly List<BugController> crossed = new List<BugController>();
        private readonly List<int> crossedIds = new List<int>();
        private Vector3 last;

        public SwordSwipe(TrailRenderer trailRenderer)
        {
            trail = trailRenderer;
            trail.emitting = false;
        }

        public bool IsActive { get; private set; }
        /// <summary>The finger that swipes, or null for the mouse.</summary>
        public TouchControl Touch { get; private set; }

        /// <summary>Starts at a point. Bugs already under the finger were hit by the tap itself.</summary>
        public void Begin(TouchControl touch, Vector3 world, IReadOnlyList<BugController> bugs)
        {
            Touch = touch;
            IsActive = true;
            last = world;
            touching.Clear();
            foreach (BugController bug in bugs)
                if (Crosses(bug, world, world)) touching.Add(bug.SpawnId);
            trail.transform.position = world;
            trail.Clear();
            trail.emitting = true;
        }

        public void Move(Vector3 world, float unscaledDeltaTime, IReadOnlyList<BugController> bugs, MainFrog mainFrog)
        {
            Vector3 from = last;
            Vector2 path = world - from;
            last = world;
            trail.transform.position = world;
            // Capped, so that a stutter never swallows a swipe.
            bool slicing = path.magnitude >= MinimumSpeed * Mathf.Min(unscaledDeltaTime, 0.05f) && path.sqrMagnitude > 0;

            // Collected first, because one cut can kill several bugs and change the list.
            crossed.Clear();
            crossedIds.Clear();
            foreach (BugController bug in bugs)
            {
                if (!Crosses(bug, from, world))
                {
                    touching.Remove(bug.SpawnId);
                    continue;
                }
                if (!slicing || !touching.Add(bug.SpawnId)) continue;
                crossed.Add(bug);
                crossedIds.Add(bug.SpawnId);
            }
            for (int i = 0; i < crossed.Count; i++)
                if (crossed[i].IsAlive && crossed[i].SpawnId == crossedIds[i]) mainFrog.Slice(crossed[i], path);
        }

        public void End()
        {
            IsActive = false;
            trail.emitting = false;
        }

        private static bool Crosses(BugController bug, Vector2 from, Vector2 to)
        {
            Vector2 center = bug.transform.position, path = to - from;
            float t = path.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(center - from, path) / path.sqrMagnitude) : 0;
            float reach = bug.TapRadius * 0.85f;
            return (from + path * t - center).sqrMagnitude <= reach * reach;
        }
    }
}
