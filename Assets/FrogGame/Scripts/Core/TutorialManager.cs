using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>The first-time hints, in the order they are shown. Append new entries; never renumber.</summary>
    public enum TutorialStep { None = -1, TapBug = 0, BuyFrog = 1, BuyPower = 2, TapGiant = 3, FlingFrog = 4, BatFrog = 5, UsePower = 6,
        HypeFrogs = 7, UnlockSpot = 8, FillSpot = 9 }

    /// <summary>
    /// Decides which first-time hint applies and remembers the ones the player has finished.
    /// A hint only shows while the player can act on it, so a frog hint waits until a frog is affordable.
    /// </summary>
    public class TutorialManager : MonoBehaviour, ISaveable
    {
        private const float HypeHintSeconds = 4f, HypeToFinish = 0.6f;

        [Tooltip("Bugs the player must squash by tapping before the tap hint goes away.")]
        [SerializeField, Min(1)] private int tapKillsToFinish = 3;
        [Tooltip("The upgrade tab the power hint points at.")]
        [SerializeField] private UpgradeTab powerTab = UpgradeTab.Frogs;

        private GameDatabase database;
        private ProgressionManager progression;
        private ShopManager shop;
        private UpgradeManager upgrades;
        private FrogManager frogs;
        private GiantBugManager giants;
        private HeroPowers powers;
        private HypeManager hype;
        private float hypeShownAt = -1;
        private int finished;

        public UpgradeTab PowerTab => powerTab;

        public void Initialize(GameDatabase gameDatabase, GameEvents events, ProgressionManager progressionManager,
            ShopManager shopManager, UpgradeManager upgradeManager, FrogManager frogManager, GiantBugManager giantManager,
            HeroPowers heroPowers, HypeManager hypeManager)
        {
            hype = hypeManager;
            powers = heroPowers;
            events.OnHeroPowerUsed += _ => Finish(TutorialStep.UsePower);
            giants = giantManager;
            events.OnGiantDefeated += () => Finish(TutorialStep.TapGiant);
            database = gameDatabase;
            progression = progressionManager;
            shop = shopManager;
            upgrades = upgradeManager;
            frogs = frogManager;
            events.OnFrogFlung += _ => Finish(TutorialStep.FlingFrog);
            events.OnFrogBatted += _ => Finish(TutorialStep.BatFrog);
            events.OnFrogPurchased += _ =>
            {
                Finish(TutorialStep.BuyFrog);
                if (IsFinished(TutorialStep.UnlockSpot)) Finish(TutorialStep.FillSpot);
            };
            events.OnUpgradePurchased += (upgrade, _) =>
            {
                if (upgrade.stat == StatType.FrogSlots) Finish(TutorialStep.UnlockSpot);
                else if (upgrade.tab == powerTab) Finish(TutorialStep.BuyPower);
            };
        }

        public bool IsFinished(TutorialStep step)
        {
            if (step == TutorialStep.TapBug && progression.BugsKilledByTaps >= tapKillsToFinish) return true;
            return (finished & Bit(step)) != 0;
        }

        /// <summary>The hint to show now, or None. Not free: checks every frog and upgrade, so avoid calling it every frame.</summary>
        public TutorialStep GetCurrent()
        {
            if (!IsFinished(TutorialStep.TapBug)) return TutorialStep.TapBug;
            // A giant is urgent: it interrupts the shop hints.
            if (!IsFinished(TutorialStep.TapGiant) && giants.Current != null) return TutorialStep.TapGiant;
            if (!IsFinished(TutorialStep.BuyFrog)) return CanBuyFrog() ? TutorialStep.BuyFrog : TutorialStep.None;
            if (!IsFinished(TutorialStep.BatFrog) && FindFrog(frog => frog.IsAirborne) != null) return TutorialStep.BatFrog;
            if (!IsFinished(TutorialStep.HypeFrogs) && frogs.LivingFrogs.Count > 0 && !UpdateHypeHint()) return TutorialStep.HypeFrogs;
            if (!IsFinished(TutorialStep.UnlockSpot) && CanUnlockSpot()) return TutorialStep.UnlockSpot;
            if (IsFinished(TutorialStep.UnlockSpot) && !IsFinished(TutorialStep.FillSpot) && CanBuyFrog()) return TutorialStep.FillSpot;
            if (!IsFinished(TutorialStep.UsePower) && powers.CanUse(HeroPower.BladeStorm)) return TutorialStep.UsePower;
            if (!IsFinished(TutorialStep.FlingFrog) && FindFrog(frog => frog.CanFling) != null) return TutorialStep.FlingFrog;
            if (!IsFinished(TutorialStep.BuyPower)) return CanBuyPower() ? TutorialStep.BuyPower : TutorialStep.None;
            return TutorialStep.None;
        }

        /// <summary>The hint stays long enough to be read, and until the player has hyped the frogs up. Returns true when finished.</summary>
        private bool UpdateHypeHint()
        {
            if (hypeShownAt < 0) hypeShownAt = Time.time;
            if (Time.time - hypeShownAt < HypeHintSeconds || hype.Value < HypeToFinish) return false;
            Finish(TutorialStep.HypeFrogs);
            return true;
        }

        /// <summary>True when every spot is taken and the player can pay for another one.</summary>
        private bool CanUnlockSpot()
        {
            if (frogs.HasFreeSlot || FindSpot(false) == null) return false;
            foreach (UpgradeData upgrade in database.upgrades)
                if (upgrade != null && upgrade.stat == StatType.FrogSlots && upgrades.CanPurchase(upgrade)) return true;
            return false;
        }

        /// <summary>The first locked spot, or the first unlocked one without a frog.</summary>
        public FrogSlot FindSpot(bool unlocked)
        {
            foreach (FrogSlot slot in frogs.Slots)
                if (slot.IsUnlocked == unlocked && slot.Count == 0) return slot;
            return null;
        }

        /// <summary>The frog a fling hint points at.</summary>
        public FrogController FindFrog(Predicate<FrogController> match)
        {
            foreach (FrogController frog in frogs.LivingFrogs)
                if (match(frog)) return frog;
            return null;
        }

        private bool CanBuyFrog()
        {
            foreach (FrogData frog in database.frogs)
                if (frog != null && frog.availableInShop && shop.GetStatus(frog) == PurchaseStatus.Available) return true;
            return false;
        }

        private bool CanBuyPower()
        {
            foreach (UpgradeData upgrade in database.upgrades)
                if (upgrade != null && upgrade.tab == powerTab && upgrade.stat != StatType.FrogSlots && upgrades.CanPurchase(upgrade)) return true;
            return false;
        }

        private void Finish(TutorialStep step)
        {
            // Buying a frog proves the player has learned to tap, too.
            finished |= Bit(step) | (step == TutorialStep.BuyFrog || step == TutorialStep.BuyPower ? Bit(TutorialStep.TapBug) : 0);
        }

        private static int Bit(TutorialStep step) => step == TutorialStep.None ? 0 : 1 << (int)step;

        public void CaptureState(SaveData save) => save.tutorialSteps = finished;

        public void RestoreState(SaveData save)
        {
            finished = save.tutorialSteps;
            // Saves from before the tutorial existed: skip what the player has already done.
            // Restored last, so the other systems already hold the saved state.
            if (frogs.LivingFrogs.Count > 0) Finish(TutorialStep.BuyFrog);
            if (save.giantsDefeated > 0) Finish(TutorialStep.TapGiant);
            foreach (UpgradeData upgrade in database.upgrades)
            {
                if (upgrade == null || upgrades.GetLevel(upgrade) == 0) continue;
                if (upgrade.stat == StatType.FrogSlots) finished |= Bit(TutorialStep.UnlockSpot) | Bit(TutorialStep.FillSpot);
                else if (upgrade.tab == powerTab) Finish(TutorialStep.BuyPower);
            }
        }
    }
}
