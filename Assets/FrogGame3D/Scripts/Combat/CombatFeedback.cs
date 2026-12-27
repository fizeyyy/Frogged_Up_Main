using System.Globalization;
using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Shows what combat does: slashes, splashes, damage numbers, camera shake and sounds. Changes no game state.</summary>
    public class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private SlashEffect slashPrefab;
        [SerializeField] private RingEffect ringPrefab;
        [SerializeField] private FloatingText numberPrefab;
        [Tooltip("Shared by every splash. Particles stay where they were emitted.")]
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private AudioManager sounds;

        [Header("Look")]
        [SerializeField] private Color slashColor = new Color(0.75f, 0.95f, 1f);
        [Tooltip("Colours of the damage numbers.")]
        [SerializeField] private AttackPalette palette;
        [SerializeField] private Color resistedColor = new Color(0.55f, 0.6f, 0.65f);
        [SerializeField] private Color criticalColor = new Color(1f, 0.82f, 0.2f);
        [SerializeField] private Color heroHurtColor = new Color(1f, 0.3f, 0.25f);
        [SerializeField] private Color dangerColor = new Color(1f, 0.45f, 0.35f);
        [SerializeField] private Color levelUpColor = new Color(0.8f, 0.55f, 1f);
        [Tooltip("Shown behind the damage the hero takes.")]
        [SerializeField] private Sprite hurtBurst;
        [SerializeField, Min(0.1f)] private float numberSize = 1f;
        [Tooltip("Further damage numbers are skipped while this many are on screen.")]
        [SerializeField, Min(1)] private int maximumNumbers = 30;
        [SerializeField, Min(1)] private int splashParticles = 9;

        private ComponentPool<SlashEffect> slashes;
        private ComponentPool<RingEffect> rings;
        private ComponentPool<FloatingText> numbers;
        private System.Action<SlashEffect> releaseSlash;
        private System.Action<RingEffect> releaseRing;
        private System.Action<FloatingText> releaseNumber;
        private FollowCamera view;
        private int activeNumbers;

        /// <summary>The trail of a normal swing.</summary>
        public Color SlashColor { get => slashColor; set => slashColor = value; }

        public void Initialize(EnemySystem enemies, SwordAttack sword, PlayerHealth health, FollowCamera followCamera,
            HelperSquad squad, PickupSystem pickups, LevelUpController levelUps,
            BossDirector boss, RunController run, SwarmMemory swarm, GodSlash godSlash)
        {
            view = followCamera;
            // The camera never turns, so numbers face it once and for all.
            transform.rotation = followCamera.transform.rotation;
            slashes = new ComponentPool<SlashEffect>(slashPrefab, transform, 3);
            numbers = new ComponentPool<FloatingText>(numberPrefab, transform, maximumNumbers);
            releaseSlash = slashes.Release;
            rings = new ComponentPool<RingEffect>(ringPrefab, transform, 6);
            releaseRing = rings.Release;
            releaseNumber = number =>
            {
                activeNumbers--;
                numbers.Release(number);
            };
            sounds.Setup();

            sword.Swung += (position, rotation, side) =>
            {
                slashes.Get().Play(position + Vector3.up * 0.9f, rotation, sword.Range, sword.Arc, side, slashColor, releaseSlash);
                sounds.Play(SoundId.TongueAttack);
            };
            enemies.Hurt += OnEnemyHurt;
            squad.Joined += frog =>
            {
                ShowRing(frog.transform.position, 1.6f, Color.white, 10);
                sounds.Play(SoundId.FrogPurchased);
            };
            pickups.CoinsCollected += _ => sounds.Play(SoundId.CoinEarned);
            swarm.Adapted += () => sounds.Play(SoundId.StageUp);
            godSlash.Ready += () => sounds.Play(SoundId.Reward);
            godSlash.Used += () => sounds.Play(SoundId.StageUp);
            boss.Arrived += _ =>
            {
                view.Shake(0.8f);
                sounds.Play(SoundId.FrogDeath);
            };
            boss.Acted += OnBossActed;
            boss.Defeated += enemy =>
            {
                ShowExplosion(enemy.Position, 6, enemy.Data.deathColor);
                Splash(enemy.Position + Vector3.up, enemy.Data.deathColor, 40);
                view.Shake(1);
                sounds.Play(SoundId.Reward);
            };
            run.Won += () =>
            {
                ShowRing(health.transform.position, 14, levelUpColor, 60);
                view.Shake(0.6f);
                sounds.Play(SoundId.Reward);
            };
            levelUps.Opened += () => sounds.Play(SoundId.StageUp);
            levelUps.Chosen += _ =>
            {
                ShowRing(health.transform.position, 2.4f, levelUpColor, 24);
                sounds.Play(SoundId.UpgradePurchased);
            };
            enemies.Killed += enemy =>
            {
                Splash(enemy.Position + Vector3.up * 0.6f, enemy.Data.deathColor, splashParticles);
                if (enemy.DiedByWeakness) Splash(enemy.Position + Vector3.up * 0.8f, palette.GetColor(enemy.LastHit), 8);
                sounds.Play(SoundId.BugDeath);
            };
            health.Hurt += amount =>
            {
                ShowNumber(-amount, health.transform.position + Vector3.right * 1.1f, heroHurtColor, 1.1f, hurtBurst);
                view.Shake(0.3f);
                sounds.Play(SoundId.BugTap);
            };
            health.Died += () =>
            {
                view.Shake(1);
                Splash(health.transform.position + Vector3.up, heroHurtColor, splashParticles * 3);
                sounds.Play(SoundId.FrogDeath);
            };
        }

        public void PlayTongue() => sounds.Play(SoundId.TongueAttack);
        public void PlayThrow() => sounds.Play(SoundId.TongueAttack);

        public void ShowSlash(Vector3 position, Quaternion rotation, float reach, float arc, Color color)
        {
            slashes.Get().Play(position + Vector3.up * 0.9f, rotation, reach, arc, 1, color, releaseSlash);
            sounds.Play(SoundId.TongueAttack);
        }

        public void ShowSparks(Vector3 position, Color color, int count) => Splash(position, color, count);

        public void ShowShout(Vector3 position, float radius, Color color)
        {
            ShowRing(position, radius, color, 24);
            ShowRing(position, radius * 0.6f, Color.white, 0);
            view.Shake(0.5f);
            sounds.Play(SoundId.StageUp);
        }

        /// <summary>Three huge cuts and a wave across the whole screen.</summary>
        public void ShowGodSlash(Vector3 position, float radius, Color color)
        {
            for (int i = 0; i < 3; i++) ShowSlash(position, Quaternion.Euler(0, 40 + i * 120, 0), radius * (1 - i * 0.18f), 230, color);
            ShowRing(position, radius, color, 60);
            view.Shake(1);
            sounds.Play(SoundId.FrogDeath);
        }

        /// <summary>A wave on the ground that shows an area, with some particles.</summary>
        public void ShowRing(Vector3 position, float radius, Color color, int particles)
        {
            // Above the lily pads, below the bugs.
            position.y = 0.16f;
            rings.Get().Play(position, radius, color, releaseRing);
            Splash(position + Vector3.up * 0.5f, color, particles);
        }

        public void ShowExplosion(Vector3 position, float radius, Color color)
        {
            ShowRing(position, radius, color, 16);
            Splash(position + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.4f), 10);
            view.Shake(0.3f);
            sounds.Play(SoundId.FrogDeath);
        }

        private void OnBossActed(BossAction action, Vector3 position, float size)
        {
            switch (action)
            {
                case BossAction.Slam:
                    ShowRing(position, size, dangerColor, 30);
                    view.Shake(0.8f);
                    sounds.Play(SoundId.FrogDeath);
                    break;
                case BossAction.Charge:
                    Splash(position, Color.white, 14);
                    sounds.Play(SoundId.TongueAttack);
                    break;
                case BossAction.Stunned:
                    ShowRing(position, size * 1.6f, Color.white, 20);
                    view.Shake(0.5f);
                    sounds.Play(SoundId.BugTap);
                    break;
                case BossAction.Enraged:
                    ShowRing(position, size, dangerColor, 40);
                    view.Shake(1);
                    sounds.Play(SoundId.FrogDeath);
                    break;
                case BossAction.Shoot:
                    Splash(position + Vector3.up, Color.white, 12);
                    view.Shake(0.2f);
                    sounds.Play(SoundId.TongueAttack);
                    break;
                case BossAction.Impact:
                    ShowRing(position, size, dangerColor, 8);
                    view.Shake(0.2f);
                    sounds.Play(SoundId.BugTap);
                    break;
                case BossAction.Summon:
                    ShowRing(position, size, dangerColor, 16);
                    sounds.Play(SoundId.TongueAttack);
                    break;
            }
        }

        private void OnEnemyHurt(Enemy enemy, DamageInfo hit)
        {
            bool resisted = hit.bubble == BubbleEffect.Resisted;
            float size = (hit.critical ? 1.5f : 1) * (resisted ? 0.75f : hit.bubble == BubbleEffect.Weak ? 1.35f : 1);
            ShowNumber(hit.amount, enemy.Position, resisted ? resistedColor : hit.critical ? criticalColor : palette.GetColor(hit.kind), size);
            if (hit.critical) view.Shake(0.18f);
            if (!enemy.IsAlive) return;
            Splash(enemy.Position + Vector3.up * 0.7f, Color.white, 3);
            sounds.Play(SoundId.BugTap);
        }

        private void ShowNumber(float amount, Vector3 position, Color color, float size, Sprite background = null)
        {
            if (activeNumbers >= maximumNumbers) return;
            activeNumbers++;
            Vector3 place = position + new Vector3(Random.Range(-0.35f, 0.35f), 1.7f, Random.Range(-0.1f, 0.3f));
            int points = amount < 0 ? Mathf.FloorToInt(amount) : Mathf.CeilToInt(amount);
            numbers.Get().Play(points.ToString(CultureInfo.InvariantCulture), background, color, place, numberSize * size, releaseNumber);
        }

        private void Splash(Vector3 position, Color color, int count)
        {
            var emit = new ParticleSystem.EmitParams { position = position, startColor = color, applyShapeToPosition = true };
            splash.Emit(emit, count);
        }
    }
}
