using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    public enum PurchaseResult
    {
        Done, NotEnoughCoins, NotEnoughDiamonds,
        /// <summary>The player level is too low.</summary>
        Locked,
        AlreadyOwned,
        /// <summary>At its highest level, or already taken today.</summary>
        Unavailable
    }

    /// <summary>How a run went.</summary>
    public struct RunResult
    {
        public bool won;
        public int pondLevel;
        public int kills;
        public int coins;
        /// <summary>Share of the boss's health that is gone.</summary>
        public float bossDamage;
    }

    /// <summary>What a run paid.</summary>
    public class RunReward
    {
        /// <summary>Collected in the run.</summary>
        public int coins;
        /// <summary>For beating the boss.</summary>
        public int diamonds;
        public int experience;
        public int levelBefore, levelAfter;
        /// <summary>Progress towards the next level, from 0 to 1.</summary>
        public float progressBefore, progressAfter;
        /// <summary>For all levels reached with this run, on top of the coins and diamonds above.</summary>
        public int levelCoins, levelDiamonds;
        /// <summary>Can be bought from now on.</summary>
        public readonly List<UnlockData> unlocked = new List<UnlockData>();
    }

    /// <summary>
    /// The player's permanent progress: level, currencies, upgrades, and what is owned and equipped. The only place that changes them.
    /// Everything is checked here, whatever a button shows, and saved at once.
    /// </summary>
    public class PlayerAccount
    {
        private const int MaximumCurrency = 999999999;
        private static readonly int Slots = Enum.GetValues(typeof(CosmeticSlot)).Length;

        private readonly PondProgress progress;
        private readonly PondSave save;
        private readonly Func<int> today;

        public ProgressionConfig Config { get; }
        public int Coins => save.coins;
        public int Diamonds => save.diamonds;

        /// <summary>The player level, starting at 1.</summary>
        public int Level { get; private set; }
        public int LevelExperience { get; private set; }
        public int LevelNeeded => Config.GetNeeded(Level);
        public bool IsMaximumLevel => Level >= Config.maximumLevel;
        public float LevelProgress => IsMaximumLevel ? 1 : (float)LevelExperience / LevelNeeded;

        /// <summary>Anything changed. Raised after saving.</summary>
        public event Action Changed;
        /// <summary>The main frog reached a new rank and its diamonds were paid.</summary>
        public event Action<HeroRank> RankedUp;

        /// <param name="currentDay">Only for tests. Days since 1970.</param>
        public PlayerAccount(PondProgress pondProgress, ProgressionConfig config, Func<int> currentDay = null)
        {
            progress = pondProgress;
            save = progress.Data;
            Config = config;
            today = currentDay ?? (() => (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400));
            Repair();
            if (save.version < PondSave.CurrentVersion) Migrate();
            RefreshLevel();
            CheckLoadout();
        }

        // ---------------------------------------------------------------- currencies

        public int GetBalance(Currency currency) => currency == Currency.Coins ? save.coins : save.diamonds;
        public bool CanAfford(Price price) => GetBalance(price.currency) >= price.amount;

        private void Earn(Currency currency, int amount)
        {
            if (amount <= 0) return;
            int balance = (int)Math.Min(MaximumCurrency, (long)GetBalance(currency) + amount);
            if (currency == Currency.Coins) save.coins = balance;
            else save.diamonds = balance;
        }

        private PurchaseResult Pay(Price price)
        {
            if (price.amount < 0) return PurchaseResult.Unavailable;
            if (!CanAfford(price)) return price.currency == Currency.Coins ? PurchaseResult.NotEnoughCoins : PurchaseResult.NotEnoughDiamonds;
            if (price.currency == Currency.Coins) save.coins -= price.amount;
            else save.diamonds -= price.amount;
            return PurchaseResult.Done;
        }

        // ---------------------------------------------------------------- upgrades

        public int GetLevel(HeroUpgradeData upgrade)
        {
            PondSave.Upgrade entry = save.upgrades.Find(item => item.id == upgrade.Id);
            return entry == null ? 0 : Mathf.Clamp(entry.level, 0, upgrade.maximumLevel);
        }

        public bool IsMaxed(HeroUpgradeData upgrade) => GetLevel(upgrade) >= upgrade.maximumLevel;
        public bool IsUnlocked(HeroUpgradeData upgrade) => Level >= upgrade.requiredLevel;
        public Price GetPrice(HeroUpgradeData upgrade) => new Price(Currency.Coins, upgrade.GetCost(GetLevel(upgrade)));
        public bool CanBuy(HeroUpgradeData upgrade) => IsUnlocked(upgrade) && !IsMaxed(upgrade) && CanAfford(GetPrice(upgrade));

        public int UpgradeCount
        {
            get
            {
                int count = 0;
                foreach (HeroUpgradeData upgrade in Config.upgrades) count += GetLevel(upgrade);
                return count;
            }
        }

        /// <summary>Position in the config's ranks.</summary>
        public int RankIndex
        {
            get
            {
                int count = UpgradeCount, rank = 0;
                for (int i = 1; i < Config.ranks.Count; i++)
                    if (count >= Config.ranks[i].upgrades) rank = i;
                return rank;
            }
        }

        public PurchaseResult Buy(HeroUpgradeData upgrade)
        {
            if (!IsUnlocked(upgrade)) return PurchaseResult.Locked;
            if (IsMaxed(upgrade)) return PurchaseResult.Unavailable;
            PurchaseResult result = Pay(GetPrice(upgrade));
            if (result != PurchaseResult.Done) return result;

            int rank = RankIndex, level = GetLevel(upgrade) + 1;
            PondSave.Upgrade entry = save.upgrades.Find(item => item.id == upgrade.Id);
            if (entry == null) save.upgrades.Add(entry = new PondSave.Upgrade { id = upgrade.Id });
            entry.level = level;
            // Upgrades are never lost, so every rank pays only once.
            HeroRank reached = RankIndex > rank ? Config.ranks[RankIndex] : null;
            if (reached != null) Earn(Currency.Diamonds, reached.diamonds);
            Commit();
            if (reached != null) RankedUp?.Invoke(reached);
            return result;
        }

        /// <summary>Gives a new run the bonuses of all bought upgrades.</summary>
        public void ApplyUpgrades(RunStats stats)
        {
            foreach (HeroUpgradeData upgrade in Config.upgrades)
            {
                int level = GetLevel(upgrade);
                if (level > 0) stats.Add(upgrade.stat, upgrade.GetBonus(level));
            }
        }

        // ---------------------------------------------------------------- frogs and abilities

        public bool Owns(UnlockData item) => item.startsOwned || save.owned.Contains(item.Id);
        public bool IsUnlocked(UnlockData item) => item.startsOwned || Level >= item.requiredLevel;
        public bool CanBuy(UnlockData item) => !Owns(item) && IsUnlocked(item) && CanAfford(item.price);
        public bool IsEquipped(UnlockData item) => Owns(item) && (item.kind == UnlockKind.Ultimate || GetLoadout(item.kind).Contains(item.Id));

        /// <summary>The first equipped frog. It starts every run beside the hero.</summary>
        public UnlockData Leader => GetEquipped(UnlockKind.Frog, 0);

        /// <summary>What sits in a slot, or null when it is empty.</summary>
        public UnlockData GetEquipped(UnlockKind kind, int slot)
        {
            List<string> loadout = GetLoadout(kind);
            return slot < loadout.Count ? FindUnlock(loadout[slot]) : null;
        }

        /// <summary>Slots the player level has opened.</summary>
        public int GetSlotCount(UnlockKind kind)
        {
            int count = 0;
            foreach (int level in kind == UnlockKind.Frog ? Config.frogSlots : Config.abilitySlots)
                if (Level >= level) count++;
            return count;
        }

        public int GetEquippedCount(UnlockKind kind) => GetLoadout(kind).Count;
        public bool HasFreeSlot(UnlockKind kind) => GetEquippedCount(kind) < GetSlotCount(kind);

        /// <summary>A bought frog or ability is equipped at once when there is room.</summary>
        public PurchaseResult Buy(UnlockData item)
        {
            if (Owns(item)) return PurchaseResult.AlreadyOwned;
            if (!IsUnlocked(item)) return PurchaseResult.Locked;
            PurchaseResult result = Pay(item.price);
            if (result != PurchaseResult.Done) return result;
            save.owned.Add(item.Id);
            if (item.kind != UnlockKind.Ultimate && HasFreeSlot(item.kind)) GetLoadout(item.kind).Add(item.Id);
            Commit();
            return result;
        }

        /// <summary>Returns false when it is not owned, already equipped, or no slot is free.</summary>
        public bool Equip(UnlockData item)
        {
            if (!Owns(item) || IsEquipped(item) || !HasFreeSlot(item.kind)) return false;
            GetLoadout(item.kind).Add(item.Id);
            Commit();
            return true;
        }

        /// <summary>The last frog has to stay, because no run can start without one.</summary>
        public bool CanUnequip(UnlockData item) =>
            item.kind != UnlockKind.Ultimate && IsEquipped(item) && (item.kind != UnlockKind.Frog || GetEquippedCount(UnlockKind.Frog) > 1);

        public bool Unequip(UnlockData item)
        {
            if (!CanUnequip(item)) return false;
            GetLoadout(item.kind).Remove(item.Id);
            Commit();
            return true;
        }

        public bool MakeLeader(UnlockData frog)
        {
            if (frog.kind != UnlockKind.Frog || !IsEquipped(frog) || Leader == frog) return false;
            save.frogs.Remove(frog.Id);
            save.frogs.Insert(0, frog.Id);
            Commit();
            return true;
        }

        /// <summary>Whether a run may offer a card. Cards of frogs and abilities have to be equipped; all others are always available.</summary>
        public bool IsAvailable(RunCard card)
        {
            foreach (UnlockData item in Config.unlocks)
                if (item.card == card) return IsEquipped(item);
            return true;
        }

        private List<string> GetLoadout(UnlockKind kind) => kind == UnlockKind.Frog ? save.frogs : save.abilities;
        private UnlockData FindUnlock(string id) => Config.unlocks.Find(item => item.Id == id);

        // ---------------------------------------------------------------- cosmetics and offers

        public bool Owns(CosmeticData item) => item.startsOwned || save.owned.Contains(item.Id);
        public bool IsWorn(CosmeticData item) => GetWorn(item.slot) == item;

        public CosmeticData GetWorn(CosmeticSlot slot)
        {
            CosmeticData worn = Config.cosmetics.Find(item => item.slot == slot && item.Id == save.outfit[(int)slot]);
            return worn != null && Owns(worn) ? worn : Config.cosmetics.Find(item => item.slot == slot && item.startsOwned);
        }

        /// <summary>A bought cosmetic is put on at once.</summary>
        public PurchaseResult Buy(CosmeticData item)
        {
            if (Owns(item)) return PurchaseResult.AlreadyOwned;
            PurchaseResult result = Pay(item.price);
            if (result != PurchaseResult.Done) return result;
            save.owned.Add(item.Id);
            save.outfit[(int)item.slot] = item.Id;
            Commit();
            return result;
        }

        public bool Wear(CosmeticData item)
        {
            if (!Owns(item) || IsWorn(item)) return false;
            save.outfit[(int)item.slot] = item.Id;
            Commit();
            return true;
        }

        /// <summary>A clock that was turned back does not bring the gift back.</summary>
        public bool IsAvailable(OfferData offer) => !offer.daily || today() > save.giftDay;

        public PurchaseResult Buy(OfferData offer)
        {
            if (!IsAvailable(offer)) return PurchaseResult.Unavailable;
            PurchaseResult result = offer.daily ? PurchaseResult.Done : Pay(offer.price);
            if (result != PurchaseResult.Done) return result;
            if (offer.daily) save.giftDay = today();
            Earn(Currency.Coins, offer.coins);
            Earn(Currency.Diamonds, offer.diamonds);
            Commit();
            return result;
        }

        // ---------------------------------------------------------------- runs

        /// <summary>The boss to fight next, starting at 1.</summary>
        public int GetPondLevel(int levelCount) => Mathf.Clamp(save.level, 1, Mathf.Max(1, levelCount));

        /// <summary>Pays for a finished run and, after a win, moves on to the next boss.</summary>
        public RunReward CompleteRun(RunResult run, int levelCount)
        {
            float experience = run.kills * Config.experiencePerKill + Mathf.Clamp01(run.bossDamage) * Config.bossExperience + (run.won ? Config.winExperience : 0);
            var reward = new RunReward
            {
                coins = Mathf.Max(0, run.coins), experience = Mathf.RoundToInt(experience),
                levelBefore = Level, progressBefore = LevelProgress
            };
            if (run.won)
            {
                reward.diamonds = run.pondLevel > save.bossesBeaten ? Config.firstWinDiamonds : Config.repeatWinDiamonds;
                save.bossesBeaten = Mathf.Max(save.bossesBeaten, run.pondLevel);
                save.level = Mathf.Min(run.pondLevel + 1, levelCount);
            }
            Earn(Currency.Coins, reward.coins);
            Earn(Currency.Diamonds, reward.diamonds);
            save.experience = (int)Math.Min(int.MaxValue, (long)save.experience + reward.experience);
            RefreshLevel();

            for (int level = reward.levelBefore + 1; level <= Level; level++)
            {
                reward.levelCoins += Config.GetLevelCoins(level);
                reward.levelDiamonds += Config.GetLevelDiamonds(level);
                foreach (UnlockData item in Config.unlocks)
                    if (item.requiredLevel == level && !Owns(item)) reward.unlocked.Add(item);
            }
            Earn(Currency.Coins, reward.levelCoins);
            Earn(Currency.Diamonds, reward.levelDiamonds);
            reward.levelAfter = Level;
            reward.progressAfter = LevelProgress;
            Commit();
            return reward;
        }

        // ---------------------------------------------------------------- saving

        private void Commit()
        {
            progress.Save();
            Changed?.Invoke();
        }

        private void RefreshLevel()
        {
            Level = 1;
            LevelExperience = save.experience;
            while (!IsMaximumLevel && LevelExperience >= LevelNeeded)
            {
                LevelExperience -= LevelNeeded;
                Level++;
            }
        }

        /// <summary>Makes damaged or hand-edited saves safe to work with.</summary>
        private void Repair()
        {
            save.coins = Mathf.Clamp(save.coins, 0, MaximumCurrency);
            save.diamonds = Mathf.Clamp(save.diamonds, 0, MaximumCurrency);
            save.experience = Mathf.Max(0, save.experience);
            save.level = Mathf.Max(1, save.level);
            save.owned ??= new List<string>();
            save.upgrades ??= new List<PondSave.Upgrade>();
            save.frogs ??= new List<string>();
            save.abilities ??= new List<string>();
            save.outfit ??= new List<string>();
            while (save.outfit.Count < Slots) save.outfit.Add("");
        }

        /// <summary>A new game gets its first loadout. Bosses beaten before player levels existed are paid for now.</summary>
        private void Migrate()
        {
            int beaten = save.level - 1;
            save.bossesBeaten = Mathf.Max(save.bossesBeaten, beaten);
            save.experience += beaten * Config.oldWinExperience;
            Earn(Currency.Coins, beaten * Config.oldWinCoins);
            Earn(Currency.Diamonds, beaten * Config.firstWinDiamonds);
            foreach (UnlockData item in Config.unlocks)
                if (item.startsOwned && item.kind != UnlockKind.Ultimate && !GetLoadout(item.kind).Contains(item.Id)) GetLoadout(item.kind).Add(item.Id);
            save.version = PondSave.CurrentVersion;
            progress.Save();
        }

        /// <summary>Drops whatever is not owned, listed twice or beyond the open slots.</summary>
        private void CheckLoadout()
        {
            foreach (UnlockKind kind in new[] { UnlockKind.Frog, UnlockKind.Ability })
            {
                List<string> loadout = GetLoadout(kind);
                var seen = new HashSet<string>();
                loadout.RemoveAll(id =>
                {
                    UnlockData item = FindUnlock(id);
                    return item == null || item.kind != kind || !Owns(item) || !seen.Add(id);
                });
                int slots = GetSlotCount(kind);
                if (loadout.Count > slots) loadout.RemoveRange(slots, loadout.Count - slots);
            }
            if (save.frogs.Count > 0) return;
            UnlockData first = Config.unlocks.Find(item => item.kind == UnlockKind.Frog && Owns(item));
            if (first != null) save.frogs.Add(first.Id);
        }
    }
}
