using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>
    /// Lays out one row of spots on both sides of the main frog and manages the frogs on them. When every spot has a frog,
    /// further frogs stack on top of the others, so capacity can exceed the number of spots.
    /// </summary>
    public class FrogManager : MonoBehaviour, ISaveable
    {
        [SerializeField] private FrogController frogPrefab;
        [SerializeField] private FrogSlot slotPrefab;

        [Header("Layout")]
        [Tooltip("Spots in the row, half on each side of the main frog. Frogs beyond this stack on top of each other.")]
        [SerializeField, Min(2)] private int slotsPerRow = 6;
        [Tooltip("Distance from the middle of the screen to the first spot on each side. Leaves room for the main frog.")]
        [SerializeField] private float middleGap = 1.8f;
        [Tooltip("Distance from the outermost spots to the edge of the play area.")]
        [SerializeField] private float edgePadding = 0.65f;
        [Tooltip("Height of the row above the bottom of the play area.")]
        [SerializeField] private float bottomMargin = 1.1f;

        [Header("Wooden Dock")]
        [Tooltip("Tiled sprite the frogs stand on, stretched across the whole screen.")]
        [SerializeField] private SpriteRenderer platform;
        [Tooltip("Height of the dock's back edge above the bottom of the play area.")]
        [SerializeField] private float platformTop = 2.2f;

        private readonly List<FrogSlot> slots = new List<FrogSlot>();
        private readonly List<FrogController> living = new List<FrogController>();
        private ComponentPool<FrogController> pool;
        private GameDatabase database;
        private GameEvents events;
        private UpgradeManager upgrades;
        private BugSpawner spawner;
        private PondView pond;
        private CombatEffects effects;

        public IReadOnlyList<FrogSlot> Slots => slots;
        public IReadOnlyList<FrogController> LivingFrogs => living;
        /// <summary>Multiplies every frog's attack speed. 1 = normal; raised by the War Cry.</summary>
        public float SpeedBoost { get; set; } = 1;
        /// <summary>Multiplies how fast frogs get ready for the next attack. Set by the player's activity, so prices, DPS and
        /// offline income, which show the frogs' normal strength, leave it out.</summary>
        public float Hype { get; set; } = 1;
        public bool HasFreeSlot => living.Count < upgrades.UnlockedSlots && FindSlot() != null;

        public void Initialize(GameConfig config, GameDatabase gameDatabase, GameEvents gameEvents, UpgradeManager upgradeManager,
            BugSpawner bugSpawner, PondView pondView, CombatEffects combatEffects)
        {
            database = gameDatabase;
            events = gameEvents;
            upgrades = upgradeManager;
            spawner = bugSpawner;
            pond = pondView;
            effects = combatEffects;

            pool = new ComponentPool<FrogController>(frogPrefab, transform);
            for (int i = 0; i < slotsPerRow; i++)
            {
                FrogSlot slot = Instantiate(slotPrefab, transform);
                slot.name = $"Frog Spot {i + 1}";
                slot.Setup(i);
                slots.Add(slot);
            }

            pond.LayoutChanged += LayoutSlots;
            events.OnUpgradePurchased += (upgrade, _) => { if (upgrade.stat == StatType.FrogSlots) RefreshSlots(); };
            LayoutSlots();
        }

        /// <summary>Damage per second of a frog type with the current upgrades, not counting abilities.</summary>
        public double GetDps(FrogData data)
        {
            double speed = Mathf.Max(0.01f, (float)upgrades.GetStat(StatType.FrogAttackSpeed, 1));
            double range = upgrades.GetStat(StatType.FrogRange, data.attackRange);
            // Same estimate as FrogController.AverageAttackCycle.
            double cycle = (data.power == FrogPower.Shuriken ? data.attackInterval
                : System.Math.Max(data.attackInterval, 1.2 * range / data.tongueSpeed)) / speed;
            return upgrades.GetStat(StatType.FrogDamage, data.baseDamage) / cycle;
        }

        public double TotalDps
        {
            get
            {
                double total = 0;
                foreach (FrogController frog in living) total += GetDps(frog.Data);
                return total;
            }
        }

        public int CountAlive(FrogData data)
        {
            int count = 0;
            foreach (FrogController frog in living)
                if (frog.Data == data) count++;
            return count;
        }

        /// <summary>Drops a new frog onto the spot with the fewest frogs.</summary>
        public FrogController SpawnInFreeSlot(FrogData data)
        {
            if (!HasFreeSlot) return null;
            return Spawn(FindSlot(), data, null);
        }

        private FrogController Spawn(FrogSlot slot, FrogData data, SaveData.Frog saved)
        {
            FrogController frog = pool.Get();
            frog.Spawn(this, slot, data, upgrades, spawner, pond, effects, saved);
            // Frogs loaded from a save appear in place; bought ones fall in.
            slot.Push(frog, saved == null);
            living.Add(frog);
            return frog;
        }

        internal void HandleAttacked(FrogController frog) => events.RaiseFrogAttacked(frog);
        internal void HandleBitten(FrogController frog, float damage) => events.RaiseFrogBitten(frog.HeadPosition, damage, false);
        internal void HandleSwallowed(FrogController frog) => events.RaiseFrogSwallowed(frog);

        /// <summary>A flung frog leaves its spot, so the frogs above it fall down. It still counts as living.</summary>
        internal void HandleFlung(FrogController frog)
        {
            frog.transform.SetParent(transform, true);
            frog.Slot.Remove(frog);
            events.RaiseFrogFlung(frog);
        }

        internal void HandleBatted(FrogController frog) => events.RaiseFrogBatted(frog);
        internal void HandleFlingHit(Vector3 position, int combo) => events.RaiseFlingHit(position, combo);

        /// <summary>The spot a falling frog lands on: one with the fewest frogs, as close as possible.</summary>
        internal FrogSlot FindLandingSlot(float x)
        {
            FrogSlot best = null;
            foreach (FrogSlot slot in slots)
            {
                if (!slot.IsUnlocked) continue;
                if (best == null || slot.Count < best.Count || (slot.Count == best.Count
                    && Mathf.Abs(slot.transform.position.x - x) < Mathf.Abs(best.transform.position.x - x))) best = slot;
            }
            return best;
        }

        internal void HandleDied(FrogController frog)
        {
            living.Remove(frog);
            // Leave the stack so the frogs above fall and a new frog can be placed while the death animation plays.
            frog.transform.SetParent(transform, true);
            frog.Slot.Remove(frog);
            events.RaiseFrogDied(frog);
        }

        internal void Recycle(FrogController frog) => pool.Release(frog);

        /// <summary>The unlocked spot with the fewest frogs; the ones nearest the main frog win ties.</summary>
        private FrogSlot FindSlot()
        {
            FrogSlot best = null;
            foreach (FrogSlot slot in slots)
                if (slot.IsUnlocked && (best == null || slot.Count < best.Count)) best = slot;
            return best;
        }

        private void RefreshSlots()
        {
            int unlocked = upgrades.UnlockedSlots;
            foreach (FrogSlot slot in slots) slot.SetUnlocked(slot.Index < unlocked);
        }

        /// <summary>One row with the middle left free for the main frog, filled outwards on alternating sides.</summary>
        private void LayoutSlots()
        {
            Rect area = pond.PlayArea;
            int perSide = (slots.Count + 1) / 2;
            float spacing = perSide > 1 ? (area.width / 2 - edgePadding - middleGap) / (perSide - 1) : 0;
            for (int i = 0; i < slots.Count; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float x = area.center.x + side * (middleGap + i / 2 * spacing);
                slots[i].SetPosition(new Vector3(x, area.yMin + bottomMargin, 0));
            }

            if (platform == null) return;
            platform.transform.position = new Vector3(0, area.yMin + platformTop, 0);
            // Wider than the screen so camera shake never shows its ends.
            platform.size = new Vector2(pond.VisibleWidth + 2, platform.sprite.bounds.size.y);
        }

        public void CaptureState(SaveData save)
        {
            // Spot by spot, bottom frog first, so the stacks load in the same order.
            foreach (FrogSlot slot in slots)
                foreach (FrogController frog in slot.Frogs)
                    if (frog.IsAlive) save.frogs.Add(Capture(frog));
            // Flung frogs are on no spot, but must not be lost.
            foreach (FrogController frog in living)
                if (frog.IsAirborne) save.frogs.Add(Capture(frog));
        }

        private static SaveData.Frog Capture(FrogController frog) => new SaveData.Frog
        {
            id = frog.Data.Id, slot = frog.Slot.Index, lifeFraction = frog.LifeFraction,
            bugsEaten = frog.BugsEaten, coinsEarned = frog.CoinsEarned,
            damage = frog.Damage, attackInterval = frog.AttackInterval, maximumLifespan = frog.MaximumLifespan
        };

        public void RestoreState(SaveData save)
        {
            RefreshSlots();
            foreach (SaveData.Frog saved in save.frogs)
            {
                FrogData data = database.FindFrog(saved.id);
                if (data == null)
                {
                    Debug.LogWarning($"Saved frog '{saved.id}' no longer exists and was skipped.");
                    continue;
                }
                if (living.Count >= upgrades.UnlockedSlots) break;
                // Saves from the two-row layout can name spots that no longer exist.
                FrogSlot slot = saved.slot >= 0 && saved.slot < slots.Count && slots[saved.slot].IsUnlocked
                    ? slots[saved.slot] : FindSlot();
                if (slot != null) Spawn(slot, data, saved);
            }
        }
    }
}
