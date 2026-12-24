using System;
using UnityEngine;

namespace FrogGame
{
    public struct BugKillInfo
    {
        public BugData data;
        public Vector3 position;
        public double rewardMultiplier;
        /// <summary>The frog that ate the bug, or null for a tap.</summary>
        public FrogController frog;
        public AttackMethod method;
        /// <summary>True when the bug's bubble was weak to this attack.</summary>
        public bool weak;
    }

    public struct RewardResult
    {
        /// <summary>Null for a bug's standard coin reward.</summary>
        public RewardData reward;
        public CurrencyData currency;
        public double amount;
        public Vector3 position;
    }

    public struct OfflineReport
    {
        public double coins;
        public double secondsAway;
        public double secondsCounted;
        public int frogsLost;
    }

    /// <summary>
    /// Message hub between systems. Systems raise and listen here
    /// instead of holding references to each other.
    /// </summary>
    public class GameEvents : MonoBehaviour
    {
        /// <summary>Arguments: new total, change.</summary>
        public event Action<double, double> OnCoinsChanged;
        public event Action<CurrencyData, double> OnCurrencyChanged;
        public event Action<double> OnIncomeChanged;
        public event Action<BugController, double> OnBugTapped;
        public event Action<BugKillInfo> OnBugKilled;
        /// <summary>A bug bit a frog. Arguments: where, the damage, and true for the main frog.</summary>
        public event Action<Vector3, float, bool> OnFrogBitten;
        public event Action<RewardResult> OnRewardReceived;
        public event Action<FrogController> OnFrogAttacked;
        public event Action<FrogController> OnFrogSwallowed;
        public event Action<FrogController> OnFrogPurchased;
        public event Action<FrogController> OnFrogDied;
        public event Action<UpgradeData, int> OnUpgradePurchased;
        public event Action<FrogSlot> OnSlotTapped;
        public event Action<FrogController> OnFrogTapped;
        public event Action<OfflineReport> OnOfflineEarnings;
        public event Action<BugController> OnGiantSpawned;
        public event Action OnGiantDefeated;
        public event Action<FrogController> OnFrogFlung;
        public event Action<HeroPower> OnHeroPowerUsed;
        public event Action<UpgradeData, UpgradeMilestone> OnPerkUnlocked;
        /// <summary>A bug survived a hit. Arguments: the bug, the damage and the attack.</summary>
        public event Action<BugController, double, AttackMethod> OnBugHurt;
        /// <summary>The main frog hit a falling frog back up.</summary>
        public event Action<FrogController> OnFrogBatted;
        /// <summary>Arguments: where, and how many hits this flight has made.</summary>
        public event Action<Vector3, int> OnFlingHit;
        /// <summary>Arguments: the method the swarm now resists, and the one it is weak to.</summary>
        public event Action<AttackMethod, AttackMethod> OnSwarmAdapted;
        /// <summary>A hit on a bubble. Argument: true when it was the weak point, false when it was blocked.</summary>
        public event Action<BugController, bool> OnBubbleHit;
        /// <summary>The main frog died. Argument: the bug that killed it. The game is paused until the player retries.</summary>
        public event Action<BugData> OnGameOver;
        /// <summary>The player moved on to the next stage. Arguments: the stage, and true when it was never reached before.</summary>
        public event Action<int, bool> OnStageStarted;

        /// <summary>The main frog reached a new level. Argument: the level.</summary>
        public event Action<int> OnMainFrogUpgraded;
        /// <summary>A new stage gave the main frog its lost health back.</summary>
        public event Action OnMainFrogHealed;

        public void RaiseCoinsChanged(double total, double change) => OnCoinsChanged?.Invoke(total, change);
        public void RaiseCurrencyChanged(CurrencyData currency, double total) => OnCurrencyChanged?.Invoke(currency, total);
        public void RaiseIncomeChanged(double perSecond) => OnIncomeChanged?.Invoke(perSecond);
        public void RaiseBugTapped(BugController bug, double damage) => OnBugTapped?.Invoke(bug, damage);
        public void RaiseBugKilled(BugKillInfo info) => OnBugKilled?.Invoke(info);
        public void RaiseFrogBitten(Vector3 position, float damage, bool main) => OnFrogBitten?.Invoke(position, damage, main);
        public void RaiseRewardReceived(RewardResult result) => OnRewardReceived?.Invoke(result);
        public void RaiseFrogAttacked(FrogController frog) => OnFrogAttacked?.Invoke(frog);
        public void RaiseFrogSwallowed(FrogController frog) => OnFrogSwallowed?.Invoke(frog);
        public void RaiseFrogPurchased(FrogController frog) => OnFrogPurchased?.Invoke(frog);
        public void RaiseFrogDied(FrogController frog) => OnFrogDied?.Invoke(frog);
        public void RaiseUpgradePurchased(UpgradeData upgrade, int level) => OnUpgradePurchased?.Invoke(upgrade, level);
        public void RaiseSlotTapped(FrogSlot slot) => OnSlotTapped?.Invoke(slot);
        public void RaiseFrogTapped(FrogController frog) => OnFrogTapped?.Invoke(frog);
        public void RaiseOfflineEarnings(OfflineReport report) => OnOfflineEarnings?.Invoke(report);
        public void RaiseGiantSpawned(BugController giant) => OnGiantSpawned?.Invoke(giant);
        public void RaiseHeroPowerUsed(HeroPower power) => OnHeroPowerUsed?.Invoke(power);
        public void RaisePerkUnlocked(UpgradeData upgrade, UpgradeMilestone milestone) => OnPerkUnlocked?.Invoke(upgrade, milestone);
        public void RaiseBugHurt(BugController bug, double damage, AttackMethod method) => OnBugHurt?.Invoke(bug, damage, method);
        public void RaiseFrogFlung(FrogController frog) => OnFrogFlung?.Invoke(frog);
        public void RaiseFrogBatted(FrogController frog) => OnFrogBatted?.Invoke(frog);
        public void RaiseFlingHit(Vector3 position, int combo) => OnFlingHit?.Invoke(position, combo);
        public void RaiseSwarmAdapted(AttackMethod resisted, AttackMethod weakness) => OnSwarmAdapted?.Invoke(resisted, weakness);
        public void RaiseBubbleHit(BugController bug, bool weak) => OnBubbleHit?.Invoke(bug, weak);
        public void RaiseStageStarted(int stage, bool first) => OnStageStarted?.Invoke(stage, first);
        public void RaiseMainFrogUpgraded(int level) => OnMainFrogUpgraded?.Invoke(level);
        public void RaiseMainFrogHealed() => OnMainFrogHealed?.Invoke();
        public void RaiseGiantDefeated() => OnGiantDefeated?.Invoke();
        public void RaiseGameOver(BugData killer) => OnGameOver?.Invoke(killer);
    }
}
