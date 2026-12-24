using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Chooses which bug a frog attacks.</summary>
    public static class FrogTargeting
    {
        public static BugController Select(IReadOnlyList<BugController> bugs, Vector2 origin, float range,
            TargetingStrategy strategy, Rect visibleArea)
        {
            BugController best = null;
            double bestScore = double.MaxValue;
            for (int i = 0; i < bugs.Count; i++)
            {
                BugController bug = bugs[i];
                if (!bug.IsAlive || bug.IsDoomed || bug.Data.ignoredByFrogs) continue;
                Vector2 position = bug.transform.position;
                // Measured to the edge of the body, so big bugs are in reach as soon as they look it.
                float distance = Mathf.Max(0, (position - origin).magnitude - bug.BodyRadius);
                // Like the player's taps, tongues reach bosses anywhere on screen.
                bool inRange = bug.Data.showBossBar || distance <= range;
                if (!inRange || position.y < visibleArea.yMin || position.y > visibleArea.yMax) continue;

                double score = Score(bug, position, distance, strategy);
                if (score >= bestScore) continue;
                bestScore = score;
                best = bug;
            }
            return best;
        }

        /// <summary>Lower is better. Distance breaks ties between equal bugs.</summary>
        private static double Score(BugController bug, Vector2 position, float distance, TargetingStrategy strategy)
        {
            switch (strategy)
            {
                case TargetingStrategy.LowestHealth: return bug.Health + distance * 1e-4;
                case TargetingStrategy.HighestReward: return -bug.Data.baseCoinReward + distance * 1e-4;
                case TargetingStrategy.ClosestToBottom: return position.y;
                default: return distance;
            }
        }
    }
}
