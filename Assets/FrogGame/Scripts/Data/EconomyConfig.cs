using UnityEngine;

namespace FrogGame
{
    [CreateAssetMenu(menuName = "Game Data/Config/Economy Config", fileName = "EconomyConfig", order = 21)]
    public class EconomyConfig : ScriptableObject
    {
        [Tooltip("The currency used as coins.")]
        public CurrencyData coins;

        [Header("Prices")]
        [Tooltip("Multiplies every frog price.")]
        [Min(0)] public double frogCostMultiplier = 1;
        [Tooltip("Every frog in the pond, of any kind, multiplies frog prices by this. Stops cheap frogs being bought in bulk.")]
        [Min(1)] public double frogCostGrowthPerFrog = 1.3;
        [Tooltip("Multiplies every upgrade price.")]
        [Min(0)] public double upgradeCostMultiplier = 1;
        [Tooltip("Share of the base price returned when a frog is released, scaled by its remaining lifespan.")]
        [Range(0, 1)] public float releaseRefund = 0.25f;

        [Header("HUD")]
        [Tooltip("Coins per second is averaged over this many seconds.")]
        [Range(2, 60)] public int incomeWindowSeconds = 10;
    }
}
