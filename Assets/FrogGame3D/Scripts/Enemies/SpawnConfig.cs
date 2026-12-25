using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Which bugs appear, how fast and where.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Spawn Config", fileName = "SpawnConfig")]
    public class SpawnConfig : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public EnemyData enemy;
            [Tooltip("Chance compared with the other entries (x = minutes).")]
            public AnimationCurve weightOverTime = AnimationCurve.Constant(0, 10, 1);
            [Tooltip("Bugs created while loading.")]
            [Min(0)] public int prewarm = 40;
        }

        public List<Entry> enemies = new List<Entry>();

        [Header("Rate (x = minutes)")]
        public AnimationCurve bugsPerSecond = AnimationCurve.Linear(0, 1.5f, 10, 8);
        [Tooltip("Bugs that arrive together.")]
        public AnimationCurve groupSizeOverTime = AnimationCurve.Linear(0, 2, 10, 6);
        [Tooltip("No new bugs appear while this many are alive.")]
        public AnimationCurve maximumAliveOverTime = AnimationCurve.Linear(0, 60, 10, 150);

        [Header("Place")]
        [Tooltip("Distance from the hero. Should be just outside the picture.")]
        [Min(1)] public float minimumDistance = 14f;
        [Min(1)] public float maximumDistance = 17f;
        [Tooltip("Bugs left behind by more than this come back in from a new side.")]
        [Min(1)] public float returnDistance = 24f;

        private void OnValidate()
        {
            maximumDistance = Mathf.Max(maximumDistance, minimumDistance);
            returnDistance = Mathf.Max(returnDistance, maximumDistance + 1);
        }
    }
}
