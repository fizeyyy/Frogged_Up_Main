using UnityEngine;
using UnityEngine.Serialization;

namespace FrogGame
{
    /// <summary>Global balance values. The linked configs hold the detailed spawn, difficulty and economy settings.</summary>
    [CreateAssetMenu(menuName = "Game Data/Config/Game Config", fileName = "GameConfig", order = 20)]
    public class GameConfig : ScriptableObject
    {
        [Header("New Game")]
        [Min(0)] public double startingCoins = 25;
        [Tooltip("Damage per tap before upgrades.")]
        [Min(0)] public double startingManualDamage = 10;

        [Header("Frog Slots")]
        [Min(1)] public int startingFrogSlots = 3;
        [Tooltip("Most frogs the pond can hold. Beyond the spots in a row, frogs stack on each other.")]
        [Min(1)] public int maximumFrogSlots = 10;

        [Header("Bugs")]
        [Min(1)] public int maximumActiveBugs = 40;

        [Header("Income")]
        [Tooltip("Multiplies every coin reward in the game.")]
        [Min(0)] public double globalCoinMultiplier = 1;

        [Header("Offline Progress")]
        [Tooltip("Share of the normal income earned while away. 0.25 = 25%.")]
        [Range(0, 1)] public float offlineEarningPercentage = 0.25f;
        [Tooltip("Time away beyond this earns nothing.")]
        [Min(0)] public float maximumOfflineHours = 8f;
        [Tooltip("Shorter absences are ignored.")]
        [Min(0)] public float minimumOfflineSeconds = 60f;
        [Tooltip("How fast frogs age while away. 0 = they sleep, 1 = normal speed. Dead frogs stop earning.")]
        [Range(0, 1)] public float offlineAgingRate = 0f;

        [Header("Saving")]
        [Min(5)] public float autosaveSeconds = 20f;

        [Header("Detailed Configs")]
        public EconomyConfig economy;
        public SpawnConfig spawning;
        [Tooltip("The main asset for tuning the game.")]
        [FormerlySerializedAs("progression")] public MasterBalance balance;

        private void OnValidate() => maximumFrogSlots = Mathf.Max(maximumFrogSlots, startingFrogSlots);
    }
}
