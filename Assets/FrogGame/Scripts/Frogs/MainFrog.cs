using System;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FrogGame
{
    /// <summary>
    /// The player's own frog. It always stands in the middle of the dock and does not use a frog spot.
    /// Bugs bite it like any other frog. When its health runs out, the game is over.
    /// It attacks only when the player taps: a tapped bug, or the lowest bug when the frog itself is tapped.
    /// </summary>
    public class MainFrog : MonoBehaviour, IPrey, ISaveable
    {
        private const float SlashDuration = 0.18f;
        /// <summary>The attack frame a new swing starts from when the previous one is still playing.</summary>
        private const int ComboFrame = 2;

        [SerializeField] private SpriteRenderer body;
        [Tooltip("Flashes on the bug that was hit.")]
        [SerializeField] private SpriteRenderer slash;

        [Header("Animation")]
        [SerializeField, Min(0.1f)] private float idleFramesPerSecond = 6f;
        [Tooltip("Seconds each attack frame is shown.")]
        [SerializeField] private float[] attackFrameSeconds = { 0.03f, 0.03f, 0.04f, 0.14f, 0.06f };
        [Tooltip("The attack frame in which the sword comes down.")]
        [SerializeField, Min(0)] private int strikeFrame = 3;

        [Header("Layout")]
        [Tooltip("Height of the feet above the bottom of the play area.")]
        [SerializeField] private float bottomMargin = 0.95f;
        [Tooltip("Size of the frog. Also scales the tap area.")]
        [SerializeField, Min(0.1f)] private float size = 1.2f;
        [Tooltip("Centre of the tap area above the feet, at size 1.")]
        [SerializeField] private float tapHeight = 0.85f;
        [SerializeField] private float tapRadius = 0.95f;

        [Header("Health")]
        [Tooltip("Top of the head above the feet, at size 1. Bugs land here.")]
        [SerializeField] private float headHeight = 1.5f;
        [SerializeField] private WorldBar healthBar;
        [SerializeField] private TMP_Text healthText;

        [Header("God Slash")]
        [Tooltip("Covers the screen: darkens it during the leap and flashes with the strike.")]
        [SerializeField] private SpriteRenderer veil;
        [Tooltip("Light behind the leaping frog.")]
        [SerializeField] private SpriteRenderer halo;
        [Tooltip("Seconds to crouch, rise, hover, follow through and fall.")]
        [SerializeField] private float[] leapSeconds = { 0.2f, 0.35f, 0.35f, 0.3f, 0.22f };
        [Tooltip("Size at the top of the leap compared with normal.")]
        [SerializeField, Min(1)] private float leapSize = 1.8f;
        [SerializeField] private Color godColor = new Color(1f, 0.85f, 0.35f);

        // One look for each tier of tap damage.
        private static readonly Color[] TierColors =
            { Color.white, new Color(0.45f, 0.9f, 1f), new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.3f) };

        private BugSpawner bugs;
        private UpgradeManager upgrades;
        private MainFrogUpgrades levels;
        private CombatEffects effects;
        private PondView pond;
        private GameEvents events;
        private MasterBalance balance;
        private float healthFraction = 1, hurt;
        private int attackFrame = -1;
        private System.Action strike;
        private int leapPhase = -1, restingOrder;
        private float leapTime;
        private float frameTime, age, slashTime, slashSize, recoil;

        public void Initialize(BugSpawner bugSpawner, PondView pondView, UpgradeManager upgradeManager,
            MainFrogUpgrades frogLevels, CombatEffects combatEffects, GameEvents gameEvents, MasterBalance masterBalance)
        {
            events = gameEvents;
            balance = masterBalance;
            upgrades = upgradeManager;
            levels = frogLevels;
            effects = combatEffects;
            bugs = bugSpawner;
            pond = pondView;
            slash.enabled = veil.enabled = halo.enabled = false;
            restingOrder = body.sortingOrder;
            pond.LayoutChanged += Place;
            // Lost health only comes back with a new stage, so every bite counts.
            events.OnStageStarted += (_, __) =>
            {
                if (healthFraction <= 0 || healthFraction >= 1) return;
                HealFully();
                events.RaiseMainFrogHealed();
            };
            Place();
        }

        /// <summary>The bug that landed the last bite.</summary>
        public event Action<BugData> Died;
        // The look follows the frog's level.
        private Sprite[] IdleFrames => levels.Current.idleFrames;
        private Sprite[] AttackFrames => levels.Current.attackFrames;

        /// <summary>The Frog Lifespan upgrade raises it, too.</summary>
        public float MaximumHealth =>
            (float)upgrades.GetStat(StatType.FrogLifespan, balance.mainFrogHealth) * levels.Current.healthMultiplier;
        public bool CanBeBitten => healthFraction > 0;
        public Vector3 HeadPosition => transform.position + Vector3.up * (headHeight * size);

        public void TakeBite(float damage, BugData bug)
        {
            // Out of reach during the God Slash.
            if (healthFraction <= 0 || IsLeaping) return;
            healthFraction = Mathf.Max(0, healthFraction - damage / MaximumHealth);
            hurt = 1;
            events.RaiseFrogBitten(HeadPosition, damage, true);
            ShowHealth();
            if (healthFraction <= 0) Died?.Invoke(bug);
        }

        public void HealFully()
        {
            healthFraction = 1;
            ShowHealth();
        }

        public void CaptureState(SaveData save) => save.mainFrogHealth = healthFraction;

        // 0 in older saves, and when the game was closed after losing.
        public void RestoreState(SaveData save) => healthFraction = save.mainFrogHealth > 0 ? Mathf.Min(1, save.mainFrogHealth) : 1;

        private void ShowHealth()
        {
            healthBar.SetFill(healthFraction);
            healthText.text = $"{Mathf.CeilToInt(healthFraction * MaximumHealth)} / {Mathf.RoundToInt(MaximumHealth)}";
        }

        private void UpdateHealth(float dt)
        {
            hurt = Mathf.MoveTowards(hurt, 0, dt * 4);
            body.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), hurt);
            ShowHealth();
        }

        private void Place()
        {
            Rect area = pond.PlayArea;
            transform.position = new Vector3(area.center.x, area.yMin + bottomMargin, 0);
        }

        public Vector3 Center => transform.position + Vector3.up * (tapHeight * size);

        /// <summary>Rises with every sword ability the player has unlocked.</summary>
        private int Tier => (upgrades.HasPerk(UpgradePerk.Cleave) ? 1 : 0) + (upgrades.HasPerk(UpgradePerk.BladeWave) ? 1 : 0)
            + (upgrades.HasPerk(UpgradePerk.CriticalSwing) ? 1 : 0);
        public Color SlashColor => TierColors[Tier];

        public Color GodColor => godColor;
        public bool IsLeaping => leapPhase >= 0;
        public float SecondsToStrike => leapSeconds[0] + leapSeconds[1] + leapSeconds[2];
        /// <summary>Follows the frog in the air, unlike Center.</summary>
        public Vector3 BodyCenter => body.bounds.center;

        /// <summary>Jumps to the middle of the pond and strikes once from there.</summary>
        public void Leap(System.Action onStrike)
        {
            if (IsLeaping) return;
            strike = onStrike;
            leapPhase = 0;
            leapTime = 0;
            attackFrame = -1;
            body.flipX = false;
            body.sortingOrder = veil.sortingOrder + 2;
            veil.enabled = halo.enabled = true;
        }

        /// <summary>A swing for show, for example when something was upgraded.</summary>
        public void Flourish()
        {
            Swing();
            recoil = 1;
        }

        public bool Contains(Vector3 world) =>
            (transform.position + Vector3.up * (tapHeight * size) - world).sqrMagnitude <= tapRadius * tapRadius * size * size;

        /// <summary>Swings at the bug closest to the dock, or at the air when there is none.</summary>
        public void Attack() => Attack(FindLowestBug());

        /// <summary>Swings at a bug and deals the player's tap damage.</summary>
        public void Attack(BugController bug)
        {
            if (IsLeaping) return;
            Swing();
            if (bug == null) return;

            Vector3 position = bug.transform.position;
            body.flipX = position.x < transform.position.x;
            ShowSlash(position, bug.Data.visualScale);
            int hitId = bug.SpawnId;
            bool critical = upgrades.HasPerk(UpgradePerk.CriticalSwing) && Random.value < 0.2f;
            if (critical) effects.Ring(position, 1.3f, TierColors[3]);
            bugs.Tap(bug, critical ? 4 : 1);
            if (upgrades.HasPerk(UpgradePerk.Cleave))
                effects.DamageArea(position, 1.6f, bugs.TapDamage * 0.5, null, AttackMethod.Sword, hitId);
            if (upgrades.HasPerk(UpgradePerk.BladeWave))
                effects.ThrowWave(Center, position - Center, bugs.TapDamage * 0.4, SlashColor);
        }

        /// <summary>One bug cut by a swipe: the same damage as a tap.</summary>
        public void Slice(BugController bug, Vector2 path)
        {
            if (IsLeaping) return;
            Swing();
            Vector3 position = bug.transform.position;
            body.flipX = position.x < transform.position.x;
            int hitId = bug.SpawnId;
            bool critical = upgrades.HasPerk(UpgradePerk.CriticalSwing) && Random.value < 0.2f;
            effects.Slash(position, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg - 90, Mathf.Max(0.8f, bug.Data.visualScale), SlashColor);
            bugs.Tap(bug, critical ? 4 : 1);
            if (upgrades.HasPerk(UpgradePerk.Cleave))
                effects.DamageArea(position, 1.6f, bugs.TapDamage * 0.5, null, AttackMethod.Sword, hitId);
        }

        /// <summary>Hits a falling frog back up.</summary>
        public void Bat(FrogController frog)
        {
            Swing();
            Vector3 position = frog.transform.position;
            body.flipX = position.x < transform.position.x;
            ShowSlash(position, 1.3f);
            frog.Bat();
        }

        private void Swing()
        {
            if (IsLeaping) return;
            // Quick taps join swings together, but never cut one off before the sword comes down.
            if (attackFrame < 0) attackFrame = 0;
            else if (attackFrame >= strikeFrame) attackFrame = ComboFrame;
            else return;
            frameTime = 0;
        }

        private void ShowSlash(Vector3 position, float size)
        {
            Vector2 direction = position - transform.position;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90 + Random.Range(-25f, 25f);
            slash.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
            slash.flipX = body.flipX;
            slashSize = Mathf.Max(0.8f, size) * (1 + 0.2f * Tier);
            slashTime = 0;
            slash.enabled = true;
            UpdateSlash(0);
        }

        private BugController FindLowestBug()
        {
            BugController best = null;
            float top = pond.PlayArea.yMax;
            foreach (BugController bug in bugs.ActiveBugs)
            {
                float y = bug.transform.position.y;
                if (!bug.IsAlive || y > top) continue;
                if (best == null || y < best.transform.position.y) best = bug;
            }
            return best;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (upgrades != null) UpdateHealth(dt);
            if (slash.enabled) UpdateSlash(dt);
            if (IsLeaping)
            {
                UpdateLeap(dt);
                return;
            }
            if (attackFrame >= 0) UpdateSwing(dt);
            if (attackFrame < 0 && IdleFrames.Length > 0)
                body.sprite = IdleFrames[(int)(age * idleFramesPerSecond) % IdleFrames.Length];

            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
            body.transform.localScale = new Vector3(1 + recoil * 0.08f, 1 - recoil * 0.08f, 1) * size;
        }

        private void UpdateLeap(float dt)
        {
            leapTime += dt;
            while (leapTime >= leapSeconds[leapPhase])
            {
                leapTime -= leapSeconds[leapPhase];
                leapPhase++;
                if (leapPhase == 3) strike();
                if (leapPhase < leapSeconds.Length) continue;
                Land();
                return;
            }

            float t = leapTime / leapSeconds[leapPhase];
            float air = leapPhase == 0 ? 0 : leapPhase == 1 ? Easing.OutCubic(t) : leapPhase < 4 ? 1 : 1 - t * t;
            float crouch = leapPhase == 0 ? Mathf.Sin(t * Mathf.PI * 0.5f) * 0.25f : 0;
            // The strike frame follows the raised sword.
            int frame = leapPhase == 1 ? 0 : leapPhase == 2 ? Mathf.Min(2, 1 + (int)(t * 2)) : leapPhase == 3 && t > 0.5f ? 4 : 3;
            body.sprite = leapPhase == 0 ? IdleFrames[0] : AttackFrames[Mathf.Min(frame, AttackFrames.Length - 1)];
            body.transform.localScale = new Vector3(1 + crouch, 1 - crouch, 1) * (size * Mathf.Lerp(1, leapSize, air));
            body.transform.localPosition = new Vector3(0, pond.PlayArea.height * 0.36f * air, 0);

            bool struck = leapPhase >= 3;
            float dark = leapPhase == 0 ? t : 1;
            float flash = leapPhase == 3 ? 1 - t : 0;
            veil.color = struck ? new Color(1f, 0.95f, 0.75f, 0.9f * flash) : new Color(0.05f, 0.03f, 0.15f, 0.65f * dark);
            halo.transform.position = BodyCenter;
            halo.transform.localScale = Vector3.one * ((2.5f + 2f * air) * (1 + 0.08f * Mathf.Sin(age * 25)));
            halo.color = new Color(godColor.r, godColor.g, godColor.b, leapPhase == 4 ? 1 - t : dark);
        }

        private void Land()
        {
            leapPhase = -1;
            recoil = 1;
            body.transform.localPosition = Vector3.zero;
            body.sortingOrder = restingOrder;
            veil.enabled = halo.enabled = false;
            pond.Shake(0.4f);
            effects.Ring(transform.position, 2, godColor);
        }

        private void UpdateSwing(float dt)
        {
            frameTime += dt;
            while (attackFrame < AttackFrames.Length && frameTime >= FrameSeconds(attackFrame))
            {
                frameTime -= FrameSeconds(attackFrame);
                attackFrame++;
                if (attackFrame == strikeFrame) recoil = 1;
            }
            if (attackFrame < AttackFrames.Length)
            {
                body.sprite = AttackFrames[attackFrame];
                return;
            }
            attackFrame = -1;
            body.flipX = false;
        }

        private float FrameSeconds(int frame) =>
            frame < attackFrameSeconds.Length ? Mathf.Max(0.01f, attackFrameSeconds[frame]) : 0.05f;

        private void UpdateSlash(float dt)
        {
            slashTime += dt;
            float t = Mathf.Clamp01(slashTime / SlashDuration);
            slash.transform.localScale = Vector3.one * (slashSize * Mathf.Lerp(0.6f, 1.15f, Easing.OutCubic(t)));
            Color color = SlashColor;
            color.a = 1 - t * t;
            slash.color = color;
            if (t >= 1) slash.enabled = false;
        }
    }
}
