using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>The main frog's special attacks: one for each attack method, and the God Slash.</summary>
    public enum HeroPower { BladeStorm = 0, WarCry = 1, FrogStorm = 2, GodSlash = 3 }

    /// <summary>
    /// Every kill charges one shared energy bar. The player decides which special attack to spend it on:
    /// each belongs to an attack method, so the best choice depends on what the swarm is weak to.
    /// The God Slash needs no energy but a long time to recharge, which no upgrade shortens.
    /// </summary>
    public class HeroPowers : MonoBehaviour
    {
        public const float MaximumEnergy = 100;

        [Header("Energy")]
        [SerializeField, Min(0)] private float perKill = 1f;
        [Tooltip("Extra energy for a kill with the attack the bubble is weak to.")]
        [SerializeField, Min(0)] private float perWeakKill = 1f;
        [SerializeField, Min(0)] private float perBat = 3f;
        [SerializeField, Min(0)] private float perGiant = 25f;

        [Header("Blade Storm")]
        [SerializeField, Min(1)] private int stormWaves = 5;
        [SerializeField, Min(0.02f)] private float stormInterval = 0.16f;
        [Tooltip("Damage of each wave compared with a tap.")]
        [SerializeField, Min(0)] private float stormDamage = 2f;

        [Header("War Cry")]
        [SerializeField, Min(0)] private float crySeconds = 6f;
        [SerializeField, Min(1)] private float crySpeed = 3f;

        [Header("God Slash")]
        [Tooltip("Seconds into a session before the first one.")]
        [SerializeField, Min(0)] private float godFirstDelay = 45f;

        private MasterBalance balance;
        private ProgressionManager progression;
        private GameEvents events;
        private BugSpawner bugs;
        private FrogManager frogs;
        private MainFrog mainFrog;
        private UpgradeManager upgrades;
        private CombatEffects effects;
        private PondView pond;
        private int wavesLeft;
        private float waveTimer, cryLeft, godLeft;

        public float Energy { get; private set; }

        public void Initialize(MasterBalance masterBalance, ProgressionManager progressionManager, GameEvents gameEvents, BugSpawner bugSpawner, FrogManager frogManager, MainFrog hero,
            UpgradeManager upgradeManager, CombatEffects combatEffects, PondView pondView)
        {
            balance = masterBalance;
            progression = progressionManager;
            events = gameEvents;
            bugs = bugSpawner;
            frogs = frogManager;
            mainFrog = hero;
            upgrades = upgradeManager;
            effects = combatEffects;
            pond = pondView;
            godLeft = godFirstDelay;
            events.OnBugKilled += info => AddEnergy((info.data.isGiant ? perGiant : perKill) + (info.weak ? perWeakKill : 0));
            events.OnFrogBatted += _ => AddEnergy(perBat);
        }

        public float GetCost(HeroPower power) => power == HeroPower.GodSlash ? 0 : balance.GetPower(power).energyCost;

        public int GetUnlockStage(HeroPower power) => balance.GetPower(power).unlockStage;
        public bool IsUnlocked(HeroPower power) => progression.HighestStage >= GetUnlockStage(power);

        /// <summary>How far an attack is charged, from 0 to 1.</summary>
        public float GetCharge(HeroPower power) =>
            Mathf.Clamp01(power == HeroPower.GodSlash ? 1 - godLeft / balance.godSlashCooldown : Energy / GetCost(power));

        /// <summary>Seconds until the God Slash is ready.</summary>
        public float GodSecondsLeft => Mathf.Max(0, godLeft);

        public bool CanUse(HeroPower power) => IsUnlocked(power) && (power == HeroPower.GodSlash ? godLeft <= 0 && !mainFrog.IsLeaping
            : Energy >= GetCost(power) && (power == HeroPower.BladeStorm ? wavesLeft == 0
                : power == HeroPower.WarCry ? cryLeft <= 0 && frogs.LivingFrogs.Count > 0
                : HasFrogToFling()));

        public void AddEnergy(float amount)
        {
            if (upgrades.HasPerk(UpgradePerk.EnergyRush)) amount *= 1.5f;
            Energy = Mathf.Min(MaximumEnergy, Energy + (float)upgrades.GetStat(StatType.EnergyGain, amount));
        }

        public bool TryUse(HeroPower power)
        {
            if (!CanUse(power)) return false;
            Energy -= GetCost(power);
            switch (power)
            {
                case HeroPower.BladeStorm:
                    wavesLeft = stormWaves * (upgrades.HasPerk(UpgradePerk.LongStorm) ? 2 : 1);
                    waveTimer = 0;
                    break;
                case HeroPower.WarCry:
                    cryLeft = crySeconds;
                    frogs.SpeedBoost = (float)upgrades.GetStat(StatType.HeroPower, crySpeed);
                    effects.Ring(mainFrog.Center, 5, new Color(1, 0.4f, 0.4f));
                    pond.Shake(0.5f);
                    break;
                case HeroPower.FrogStorm:
                    LaunchAll();
                    break;
                case HeroPower.GodSlash:
                    godLeft = balance.godSlashCooldown;
                    foreach (BugController bug in bugs.ActiveBugs) bug.Hold(mainFrog.SecondsToStrike + 0.1f);
                    mainFrog.Leap(GodStrike);
                    break;
            }
            events.RaiseHeroPowerUsed(power);
            return true;
        }

        public void Tick(float deltaTime)
        {
            godLeft -= deltaTime;
            if (cryLeft > 0)
            {
                cryLeft -= deltaTime;
                if (cryLeft <= 0) frogs.SpeedBoost = 1;
            }
            if (wavesLeft <= 0) return;
            waveTimer -= deltaTime;
            if (waveTimer > 0) return;
            waveTimer = stormInterval;
            wavesLeft--;
            StormWave();
        }

        /// <summary>Kills everything that can be seen, giants included.</summary>
        private void GodStrike()
        {
            Rect area = pond.PlayArea;
            pond.Shake(1f);
            for (int i = 0; i < 3; i++)
                effects.Slash(area.center + UnityEngine.Random.insideUnitCircle, 35 + i * 60, 9, mainFrog.GodColor);
            effects.Ring(mainFrog.BodyCenter, 9, mainFrog.GodColor);
            // Backwards, because killed bugs leave the list.
            for (int i = bugs.ActiveBugs.Count - 1; i >= 0; i--)
            {
                BugController bug = bugs.ActiveBugs[i];
                // A giant counts as soon as its health bar shows, even while it is still sliding in.
                if (bug.BottomY > area.yMax && !bug.Data.isGiant) continue;
                effects.Slash(bug.transform.position, UnityEngine.Random.Range(0, 360f), Mathf.Max(0.8f, bug.Data.visualScale), mainFrog.GodColor);
                bug.TakeDamage(1e300, null, AttackMethod.Divine);
            }
        }

        private void StormWave()
        {
            double damage = upgrades.GetStat(StatType.HeroPower, bugs.TapDamage * stormDamage);
            float top = pond.PlayArea.yMax;
            mainFrog.Flourish();
            pond.Shake(0.25f);
            // Backwards, because killed bugs leave the list.
            for (int i = bugs.ActiveBugs.Count - 1; i >= 0; i--)
            {
                BugController bug = bugs.ActiveBugs[i];
                if (bug.transform.position.y > top) continue;
                effects.Slash(bug.transform.position, UnityEngine.Random.Range(0, 360f), Mathf.Max(0.8f, bug.Data.visualScale), mainFrog.SlashColor);
                bug.TakeDamage(damage, null, AttackMethod.Sword, 1, stormDamage);
            }
        }

        private bool HasFrogToFling()
        {
            foreach (FrogController frog in frogs.LivingFrogs)
                if (frog.CanFling) return true;
            return false;
        }

        private void LaunchAll()
        {
            pond.Shake(0.5f);
            mainFrog.Flourish();
            float power = (float)upgrades.GetStat(StatType.HeroPower, 1.5);
            for (int i = frogs.LivingFrogs.Count - 1; i >= 0; i--)
                frogs.LivingFrogs[i].Launch(new Vector2(UnityEngine.Random.Range(-0.6f, 0.6f), 1), power);
        }
    }
}
