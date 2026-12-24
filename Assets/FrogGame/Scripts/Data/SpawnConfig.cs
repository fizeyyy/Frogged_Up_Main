using UnityEngine;

namespace FrogGame
{
    public enum SpawnPositionMode
    {
        [Tooltip("Anywhere across the top.")]
        RandomAcrossWidth,
        [Tooltip("At one of the listed positions, plus jitter.")]
        FixedPositions
    }

    [CreateAssetMenu(menuName = "Game Data/Config/Spawn Config", fileName = "SpawnConfig", order = 22)]
    public class SpawnConfig : ScriptableObject
    {
        [Header("Timing")]
        [Tooltip("The spawn interval never gets shorter than this.")]
        [Min(0.02f)] public float minimumInterval = 0.12f;
        [Tooltip("Random variation of each interval. 0.3 = up to 30% shorter or longer.")]
        [Range(0, 0.9f)] public float intervalRandomness = 0.3f;

        [Header("Position")]
        public SpawnPositionMode positionMode = SpawnPositionMode.RandomAcrossWidth;
        [Tooltip("Fixed Positions only: 0 = left edge, 1 = right edge.")]
        [Range(0, 1)] public float[] positions = { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f };
        [Tooltip("Fixed Positions only: random sideways offset in units.")]
        [Min(0)] public float positionJitter = 0.3f;
        [Tooltip("Distance kept from the sides of the play area.")]
        [Min(0)] public float edgePadding = 0.8f;
        [Tooltip("How far above the top of the screen bugs appear.")]
        [Min(0)] public float heightAboveScreen = 0.8f;
    }
}
