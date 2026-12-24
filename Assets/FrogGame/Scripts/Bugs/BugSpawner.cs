using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Spawns, tracks and recycles bugs.</summary>
    public class BugSpawner : MonoBehaviour
    {
        [SerializeField] private BugController bugPrefab;
        [SerializeField, Min(0)] private int prewarmCount = 20;

        private readonly List<BugController> activeBugs = new List<BugController>();
        private ComponentPool<BugController> pool;
        private GameConfig config;
        private GameDatabase database;
        private GameEvents events;
        private UpgradeManager upgrades;
        private MainFrogUpgrades heroLevels;
        private ProgressionManager progression;
        private PondView pond;
        private SwarmManager swarm;
        private FrogManager frogs;
        private MainFrog mainFrog;
        private float timer;

        /// <summary>Bugs that can currently be hit.</summary>
        public IReadOnlyList<BugController> ActiveBugs => activeBugs;

        public float CurrentInterval => Mathf.Max(config.spawning.minimumInterval,
            config.balance.startingSpawnInterval / (float)upgrades.GetStat(StatType.SpawnRate, 1) / progression.SpawnRateMultiplier);

        public void Initialize(GameConfig gameConfig, GameDatabase gameDatabase, GameEvents gameEvents,
            UpgradeManager upgradeManager, MainFrogUpgrades frogLevels, ProgressionManager progressionManager,
            PondView pondView, SwarmManager swarmManager)
        {
            config = gameConfig;
            database = gameDatabase;
            events = gameEvents;
            upgrades = upgradeManager;
            heroLevels = frogLevels;
            progression = progressionManager;
            pond = pondView;
            swarm = swarmManager;
            pond.LayoutChanged += () =>
            {
                foreach (BugController bug in activeBugs) bug.SetArea(pond.PlayArea);
            };
            pool = new ComponentPool<BugController>(bugPrefab, transform, prewarmCount);
        }

        /// <summary>Tells the bugs whom they can bite.</summary>
        public void SetPrey(FrogManager frogManager, MainFrog playerFrog)
        {
            frogs = frogManager;
            mainFrog = playerFrog;
        }

        /// <summary>
        /// The closest frog: the main frog or the top frog of a spot. Only sideways distance counts,
        /// or the tall main frog would attract nearly every bug.
        /// </summary>
        internal IPrey FindPrey(Vector3 position)
        {
            IPrey best = mainFrog;
            float nearest = Mathf.Abs(mainFrog.HeadPosition.x - position.x);
            foreach (FrogController frog in frogs.LivingFrogs)
            {
                if (!frog.CanBeBitten) continue;
                float distance = Mathf.Abs(frog.HeadPosition.x - position.x);
                if (distance >= nearest) continue;
                nearest = distance;
                best = frog;
            }
            return best;
        }

        internal float GetBiteDamage(BugData bug) => bug.biteDamage * progression.BiteMultiplier;

        /// <summary>Below 1 while the dock covers part of the pond, so bugs still take as long to cross it.</summary>
        internal float VerticalScale => pond.VerticalScale;

        public void Tick(float deltaTime)
        {
            timer -= deltaTime;
            if (timer > 0) return;
            float randomness = config.spawning.intervalRandomness;
            timer = CurrentInterval * Random.Range(1 - randomness, 1 + randomness);
            if (activeBugs.Count < config.maximumActiveBugs)
                Spawn(SpawnTable.Pick(database.bugs, progression.Stage));
        }

        /// <summary>Spawns a bug at a chosen x or a random one. Its strength and reward follow the current stage.</summary>
        public BugController Spawn(BugData data, float? x = null)
        {
            if (data == null) return null;
            Rect area = pond.PlayArea;
            float height = config.spawning.heightAboveScreen * Mathf.Max(1, data.visualScale);
            BugController bug = pool.Get();
            bug.Spawn(this, data, new Vector3(x ?? PickX(area), area.yMax + height, 0), area,
                data.health * progression.HealthMultiplier,
                data.movementSpeed * progression.SpeedMultiplier, progression.RewardMultiplier);
            // Giants never learn: they are a contest of their own.
            if (!data.isGiant && swarm.RollBubble()) bug.GrowBubble(swarm);
            if (!data.isGiant && upgrades.HasPerk(UpgradePerk.GoldenSwarm) && Random.value < 0.08f) bug.Gild();
            activeBugs.Add(bug);
            return bug;
        }

        /// <summary>Damage of one swing of the main frog.</summary>
        public double TapDamage => upgrades.GetStat(StatType.ManualDamage, config.startingManualDamage) * heroLevels.Current.damageMultiplier;

        /// <summary>Damages a bug because the player tapped it.</summary>
        public void Tap(BugController bug, double multiplier = 1)
        {
            double damage = TapDamage * multiplier * bug.Data.manualTapDamageMultiplier;
            events.RaiseBugTapped(bug, damage);
            bug.TakeDamage(damage, null, AttackMethod.Sword, 1, multiplier);
        }

        internal void HandleKilled(BugController bug, FrogController frog, AttackMethod method, double rewardBoost, bool weak)
        {
            activeBugs.Remove(bug);
            events.RaiseBugKilled(new BugKillInfo
            {
                data = bug.Data, position = bug.transform.position,
                rewardMultiplier = bug.RewardMultiplier * rewardBoost, frog = frog, method = method, weak = weak
            });
        }

        internal void HandleHurt(BugController bug, double damage, AttackMethod method) => events.RaiseBugHurt(bug, damage, method);
        internal void HandleBubbleHit(BugController bug, bool weak) => events.RaiseBubbleHit(bug, weak);

        internal void Recycle(BugController bug) => pool.Release(bug);

        /// <summary>Removes every bug on screen without rewards.</summary>
        public void ClearAll()
        {
            foreach (BugController bug in activeBugs) pool.Release(bug);
            activeBugs.Clear();
            timer = 1f;
        }

        private float PickX(Rect area)
        {
            SpawnConfig spawning = config.spawning;
            float min = area.xMin + spawning.edgePadding, max = area.xMax - spawning.edgePadding;
            if (spawning.positionMode == SpawnPositionMode.FixedPositions && spawning.positions.Length > 0)
            {
                float x = Mathf.Lerp(area.xMin, area.xMax, spawning.positions[Random.Range(0, spawning.positions.Length)]);
                return Mathf.Clamp(x + Random.Range(-spawning.positionJitter, spawning.positionJitter), min, max);
            }
            return Random.Range(min, max);
        }
    }
}
