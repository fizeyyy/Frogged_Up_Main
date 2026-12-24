using System;
using UnityEngine;

namespace FrogGame
{
    public enum PurchaseStatus { Available, Locked, CannotAfford, NoFreeSlot }

    /// <summary>Rules for buying and releasing frogs.</summary>
    public class ShopManager : MonoBehaviour
    {
        private GameConfig config;
        private GameEvents events;
        private EconomyManager economy;
        private ProgressionManager progression;
        private FrogManager frogs;

        public void Initialize(GameConfig gameConfig, GameEvents gameEvents, EconomyManager economyManager,
            ProgressionManager progressionManager, FrogManager frogManager)
        {
            config = gameConfig;
            events = gameEvents;
            economy = economyManager;
            progression = progressionManager;
            frogs = frogManager;
        }

        /// <summary>Grows with frogs of the same kind and, more gently, with every frog in the pond.</summary>
        public double GetCost(FrogData frog) => Math.Ceiling(
            frog.purchaseCost * Math.Pow(frog.costGrowthPerOwned, frogs.CountAlive(frog))
            * Math.Pow(config.economy.frogCostGrowthPerFrog, frogs.LivingFrogs.Count) * config.economy.frogCostMultiplier);

        public PurchaseStatus GetStatus(FrogData frog)
        {
            if (!IsUnlocked(frog)) return PurchaseStatus.Locked;
            if (!frogs.HasFreeSlot) return PurchaseStatus.NoFreeSlot;
            return economy.CanAfford(frog.purchaseCurrency, GetCost(frog)) ? PurchaseStatus.Available : PurchaseStatus.CannotAfford;
        }

        public bool TryBuyFrog(FrogData frog)
        {
            if (frog == null || GetStatus(frog) != PurchaseStatus.Available) return false;
            if (!economy.TrySpend(frog.purchaseCurrency, GetCost(frog))) return false;
            events.RaiseFrogPurchased(frogs.SpawnInFreeSlot(frog));
            return true;
        }

        public double GetReleaseRefund(FrogController frog) => Math.Floor(
            frog.Data.purchaseCost * config.economy.frogCostMultiplier * config.economy.releaseRefund * frog.LifeFraction);

        public void ReleaseFrog(FrogController frog)
        {
            if (frog == null || !frog.IsAlive) return;
            economy.Add(frog.Data.purchaseCurrency, GetReleaseRefund(frog), false);
            frog.Die();
        }

        public bool IsUnlocked(FrogData frog) => progression.HighestStage >= frog.unlockStage;
    }
}
