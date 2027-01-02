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

    /// <summary>One day in the week of daily rewards.</summary>
    public enum DailyState
    {
        Taken,
        /// <summary>Free, but only today.</summary>
        Today,
        /// <summary>Over, but can still be had for watching an ad.</summary>
        Missed,
        Coming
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
        public readonly List<CosmeticData> outfits = new List<CosmeticData>();
        /// <summary>The collected coins were paid a second time.</summary>
        public bool doubled;
    }

    /// <summary>
    /// The player's permanent progress: level, currencies, upgrades, and what is owned and equipped. The only place that changes them.
    /// Everything is checked here, whatever a button shows, and saved at once.
    /// </summary>
    public class PlayerAccount
    {
        private const int MaximumCurrency = 999999999, MaximumPayments = 100;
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

        /// <param name="currentDay">Only for tests. Days since 1970; a new one begins at midnight where the player lives.</param>
        public PlayerAccount(PondProgress pondProgress, ProgressionConfig config, Func<int> currentDay = null)
        {
            progress = pondProgress;
            save = progress.Data;
            Config = config;
            today = currentDay ?? (() => (DateTime.Today - new DateTime(1970, 1, 1)).Days);
            Repair();
            if (save.version < PondSave.CurrentVersion) Migrate();
            RefreshLevel();
            CheckLoadout();
            if (CheckOnboarding()) progress.Save();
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
        public Price GetPrice(HeroUpgradeData upgrade) => new Price(Currency.Coins, upgrade.GetCost(GetLevel(upgrade), Config.balance.upgradePrices));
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

        /// <summary>The model of the main frog at its rank.</summary>
        public HeroLook Look => Config.ranks[RankIndex].look;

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
            CheckOnboarding();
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
        public bool IsUnlocked(CosmeticData item) => item.startsOwned || Level >= item.requiredLevel;
        public bool CanBuy(CosmeticData item) => !Owns(item) && IsUnlocked(item) && CanAfford(item.price);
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
            if (!IsUnlocked(item)) return PurchaseResult.Locked;
            PurchaseResult result = Pay(item.price);
            if (result != PurchaseResult.Done) return result;
            save.owned.Add(item.Id);
            save.outfit[(int)item.slot] = item.Id;
            CheckOnboarding();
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

        public bool IsAvailable(OfferData offer) => !offer.NeedsAd || GetAdsLeft(offer) > 0;

        /// <summary>How often an offer can still be taken today for watching an ad.</summary>
        public int GetAdsLeft(OfferData offer) =>
            Mathf.Max(0, offer.adsPerDay - (today() > save.adDay ? 0 : save.adOffers.FindAll(id => id == offer.Id).Count));

        /// <summary>Pays for an ad that was watched to the end.</summary>
        public PurchaseResult ClaimForAd(OfferData offer)
        {
            if (!offer.NeedsAd || !IsAvailable(offer)) return PurchaseResult.Unavailable;
            if (today() > save.adDay)
            {
                save.adDay = today();
                save.adOffers.Clear();
            }
            save.adOffers.Add(offer.Id);
            Earn(Currency.Coins, offer.coins);
            Earn(Currency.Diamonds, offer.diamonds);
            Commit();
            return PurchaseResult.Done;
        }

        public PurchaseResult Buy(OfferData offer)
        {
            if (offer.NeedsAd || offer.IsPurchase) return PurchaseResult.Unavailable;
            PurchaseResult result = Pay(offer.price);
            if (result != PurchaseResult.Done) return result;
            Earn(Currency.Coins, offer.coins);
            Earn(Currency.Diamonds, offer.diamonds);
            Commit();
            return result;
        }

        /// <summary>
        /// Hands out what was paid with real money. Done and AlreadyOwned mean that the store may close the payment. Unavailable
        /// means that nothing was given, because it could not be saved.
        /// </summary>
        /// <param name="payment">The store's ID of this payment.</param>
        public PurchaseResult Deliver(OfferData offer, string payment)
        {
            if (!offer.IsPurchase) return PurchaseResult.Unavailable;
            bool known = !string.IsNullOrEmpty(payment);
            if (known && save.payments.Contains(payment)) return PurchaseResult.AlreadyOwned;
            int coins = save.coins, diamonds = save.diamonds;
            Earn(Currency.Coins, offer.coins);
            Earn(Currency.Diamonds, offer.diamonds);
            if (known) save.payments.Add(payment);
            if (!progress.Save())
            {
                save.coins = coins;
                save.diamonds = diamonds;
                if (known) save.payments.Remove(payment);
                return PurchaseResult.Unavailable;
            }
            // A payment is closed within days, so old IDs never come back.
            if (save.payments.Count > MaximumPayments) save.payments.RemoveRange(0, save.payments.Count - MaximumPayments);
            Changed?.Invoke();
            return PurchaseResult.Done;
        }

        // ---------------------------------------------------------------- daily rewards

        /// <summary>Days since 1970.</summary>
        public int Today => today();

        /// <summary>The first reward starts a week. When the week is over, the next one starts whenever the player comes back.</summary>
        private bool IsWeekOver => save.dailyStart == 0 || today() - save.dailyStart >= Config.dailyRewards.Count;

        /// <summary>The day of the week, starting at 0. Negative when the clock was turned back.</summary>
        public int DailyDay => IsWeekOver ? 0 : today() - save.dailyStart;

        public bool HasDailyReward => GetDailyState(DailyDay) == DailyState.Today;

        public bool HasMissedDays
        {
            get
            {
                for (int i = 0; i < DailyDay; i++)
                    if (GetDailyState(i) == DailyState.Missed) return true;
                return false;
            }
        }

        public DailyState GetDailyState(int day)
        {
            if (day < 0 || day >= Config.dailyRewards.Count) return DailyState.Coming;
            if (!IsWeekOver && save.dailyTaken.Contains(day)) return DailyState.Taken;
            return day == DailyDay ? DailyState.Today : day < DailyDay ? DailyState.Missed : DailyState.Coming;
        }

        /// <param name="watchedAd">Missed days are only paid for an ad that was watched to the end.</param>
        public PurchaseResult TakeDaily(int day, bool watchedAd)
        {
            DailyState state = GetDailyState(day);
            if (state != DailyState.Today && !(state == DailyState.Missed && watchedAd)) return PurchaseResult.Unavailable;
            if (IsWeekOver)
            {
                save.dailyStart = today();
                save.dailyTaken.Clear();
            }
            save.dailyTaken.Add(day);
            Earn(Currency.Coins, Config.dailyRewards[day].coins);
            Earn(Currency.Diamonds, Config.dailyRewards[day].diamonds);
            Commit();
            return PurchaseResult.Done;
        }

        // ---------------------------------------------------------------- runs

        /// <summary>The level to play next, starting at 1. There is no last one: the bosses return stronger.</summary>
        public int PondLevel => Mathf.Max(1, save.level);

        /// <summary>Pays for a finished run and, after a win, moves on to the next boss.</summary>
        public RunReward CompleteRun(RunResult run)
        {
            float experience = run.kills * Config.experiencePerKill + Mathf.Clamp01(run.bossDamage) * Config.bossExperience + (run.won ? Config.winExperience : 0);
            int diamonds = 0;
            if (run.won)
            {
                diamonds = run.pondLevel > save.bossesBeaten ? Config.firstWinDiamonds : Config.repeatWinDiamonds;
                save.bossesBeaten = Mathf.Max(save.bossesBeaten, run.pondLevel);
                save.level = run.pondLevel + 1;
            }
            return Pay(run.coins, diamonds, Mathf.RoundToInt(experience));
        }

        /// <summary>Pays the collected coins of a run a second time. Rewards for player levels stay as they are.</summary>
        public bool DoubleCoins(RunReward reward)
        {
            if (reward.doubled || reward.coins <= 0) return false;
            reward.doubled = true;
            Earn(Currency.Coins, reward.coins);
            Commit();
            return true;
        }

        private RunReward Pay(int coins, int diamonds, int experience)
        {
            var reward = new RunReward
            {
                coins = Mathf.Max(0, coins), diamonds = diamonds, experience = experience, levelBefore = Level, progressBefore = LevelProgress
            };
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
                foreach (CosmeticData item in Config.cosmetics)
                    if (item.requiredLevel == level && !Owns(item)) reward.outfits.Add(item);
            }
            Earn(Currency.Coins, reward.levelCoins);
            Earn(Currency.Diamonds, reward.levelDiamonds);
            reward.levelAfter = Level;
            reward.progressAfter = LevelProgress;
            CheckOnboarding();
            Commit();
            return reward;
        }

        // ---------------------------------------------------------------- onboarding

        public OnboardingStep Onboarding => Config.onboarding != null ? save.onboarding : OnboardingStep.Done;

        /// <summary>The easy battle a new player has to win next, or null for a battle of the normal game.</summary>
        public OnboardingBattle OnboardingBattle => Onboarding switch
        {
            OnboardingStep.FirstBattle => Config.onboarding.firstBattle,
            OnboardingStep.SecondBattle => Config.onboarding.secondBattle,
            _ => null
        };

        public bool Knows(BattleLesson lesson) => (save.lessons & lesson) != 0;

        public void Learn(BattleLesson lesson)
        {
            if (Knows(lesson)) return;
            save.lessons |= lesson;
            Commit();
        }

        /// <summary>Pays for an easy battle. A win leads to the next step; the levels of the normal game stay untouched.</summary>
        public RunReward CompleteOnboardingBattle(RunResult run)
        {
            OnboardingBattle battle = OnboardingBattle;
            if (battle == null || !run.won)
            {
                run.won = false;
                return CompleteRun(run);
            }
            save.onboarding++;
            return Pay(run.coins + battle.coins, battle.diamonds, Mathf.Max(battle.experience, Config.GetTotalExperience(battle.playerLevel) - save.experience));
        }

        /// <summary>The player has seen everything and starts the normal game.</summary>
        public void FinishOnboarding()
        {
            if (Onboarding != OnboardingStep.FinalBattle) return;
            save.onboarding = OnboardingStep.Done;
            Commit();
        }

        /// <summary>
        /// Moves on when the thing to buy is owned, or cannot be bought at all. Makes sure it can be paid for, because nothing else is
        /// open to the player. Returns whether anything changed.
        /// </summary>
        private bool CheckOnboarding()
        {
            OnboardingStep before = Onboarding;
            int coins = save.coins, diamonds = save.diamonds;
            UnlockData unlock = before != OnboardingStep.Done ? Config.onboarding.unlock : null;
            CosmeticData cosmetic = before != OnboardingStep.Done ? Config.onboarding.cosmetic : null;
            if (Onboarding == OnboardingStep.BuyUnlock)
            {
                if (unlock == null || Owns(unlock) || !IsUnlocked(unlock)) save.onboarding = OnboardingStep.Customize;
                else Lend(unlock.price);
            }
            if (Onboarding == OnboardingStep.Customize)
            {
                if (cosmetic == null || Owns(cosmetic) || !IsUnlocked(cosmetic)) save.onboarding = OnboardingStep.FinalBattle;
                else Lend(cosmetic.price);
            }
            return before != Onboarding || coins != save.coins || diamonds != save.diamonds;
        }

        private void Lend(Price price) => Earn(price.currency, price.amount - GetBalance(price.currency));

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
            save.adOffers ??= new List<string>();
            save.dailyTaken ??= new List<int>();
            save.payments ??= new List<string>();
            save.onboarding = (OnboardingStep)Mathf.Clamp((int)save.onboarding, 0, (int)OnboardingStep.Done);
            while (save.outfit.Count < Slots) save.outfit.Add("");
        }

        private void Migrate()
        {
            // Whoever has played before knows the game.
            save.onboarding = save.HasProgress ? OnboardingStep.Done : OnboardingStep.FirstBattle;
            if (save.version < 1) StartPlayerLevels();
            save.version = PondSave.CurrentVersion;
            progress.Save();
        }

        /// <summary>A new game gets its first loadout. Bosses beaten before player levels existed are paid for now.</summary>
        private void StartPlayerLevels()
        {
            int beaten = save.level - 1;
            save.bossesBeaten = Mathf.Max(save.bossesBeaten, beaten);
            save.experience += beaten * Config.oldWinExperience;
            Earn(Currency.Coins, beaten * Config.oldWinCoins);
            Earn(Currency.Diamonds, beaten * Config.firstWinDiamonds);
            foreach (UnlockData item in Config.unlocks)
                if (item.startsOwned && item.kind != UnlockKind.Ultimate && !GetLoadout(item.kind).Contains(item.Id)) GetLoadout(item.kind).Add(item.Id);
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
