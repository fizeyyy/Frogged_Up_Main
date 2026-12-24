using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Weighted random choice between the bugs allowed at a stage.</summary>
    public static class SpawnTable
    {
        public static float GetWeight(BugData bug, int stage) =>
            bug != null && stage >= bug.firstStage ? Mathf.Max(0, bug.spawnWeight) : 0;

        public static BugData Pick(List<BugData> bugs, int stage)
        {
            float total = 0;
            foreach (BugData bug in bugs) total += GetWeight(bug, stage);
            if (total <= 0) return null;

            float roll = Random.value * total;
            BugData last = null;
            foreach (BugData bug in bugs)
            {
                float weight = GetWeight(bug, stage);
                if (weight <= 0) continue;
                last = bug;
                roll -= weight;
                if (roll < 0) break;
            }
            return last;
        }
    }
}
