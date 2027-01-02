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
        [SerializeField] private Color dustColor = new Color(0.72f, 0.58f, 0.38f);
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
        private Transform hero;
        private float slowFactor = 1, slowLeft;

        /// <summary>Speed of the battle: below 1 for a moment after something big.</summary>
        public float TimeFactor => slowLeft > 0 ? slowFactor : 1;

        public void TickTime(float realDeltaTime) => slowLeft -= realDeltaTime;

        /// <summary>Slow motion. A weaker one never replaces a stronger one that still runs.</summary>
        private void Slow(float factor, float seconds)
        {
            if (slowLeft > 0 && slowFactor < factor) return;
            slowFactor = factor;
            slowLeft = seconds;
        }

        /// <summary>The trail of a normal swing.</summary>
        public Color SlashColor { get => slashColor; set => slashColor = value; }

        public void Initialize(EnemySystem enemies, SwordAttack sword, PlayerHealth health, FollowCamera followCamera,
            HelperSquad squad, PickupSystem pickups, LevelUpController levelUps,
            BossDirector boss, RunController run, SwarmMemory swarm, GodSlash godSlash)
        {
            view = followCamera;
            hero = health.transform;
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
                sounds.Play(SoundId.SwordSwing);
            };
            enemies.Hurt += OnEnemyHurt;
            squad.Joined += frog =>
            {
                ShowRing(frog.transform.position, 1.6f, Color.white, 10);
                sounds.Play(SoundId.FrogPurchased);
            };
            squad.Left += frog => ShowRing(frog.transform.position, 1.6f, Color.white, 10);
            pickups.CoinsCollected += _ => sounds.Play(SoundId.CoinEarned);
            pickups.ExperienceCollected += _ => sounds.Play(SoundId.Pearl);
            swarm.Adapted += () => sounds.Play(SoundId.Bubbles);
            godSlash.Ready += () =>
            {
                sounds.Play(SoundId.GodReady);
                Haptics.Play(HapticStrength.Light);
            };
            godSlash.Used += () =>
            {
                // Its hit comes when the hero lands.
                sounds.Play(SoundId.GodSlash);
                Haptics.Play(HapticStrength.Medium);
            };
            boss.Arrived += _ =>
            {
                view.Shake(0.8f);
                sounds.Play(SoundId.BossArrive);
                Haptics.Play(HapticStrength.Heavy);
            };
            boss.Acted += OnBossActed;
            boss.PhaseChanged += phase => sounds.SetIntensity(phase.enraged ? 1 : 0.55f);
            boss.Defeated += enemy =>
            {
                ShowExplosion(enemy.Position, 6, enemy.Data.deathColor);
                Splash(enemy.Position + Vector3.up, enemy.Data.deathColor, 40);
                view.Shake(1);
                Slow(0.2f, 1.1f);
                sounds.Play(SoundId.BossDefeated);
                sounds.SetIntensity(0);
                Haptics.Play(HapticStrength.Heavy);
            };
            run.Lost += () => sounds.Play(SoundId.Defeat);
            run.Won += () =>
            {
                ShowRing(health.transform.position, 14, levelUpColor, 60);
                view.Shake(0.6f);
                sounds.Play(SoundId.Victory);
            };
            levelUps.Opened += () =>
            {
                sounds.Play(SoundId.LevelUp);
                Haptics.Play(HapticStrength.Medium);
            };
            levelUps.Chosen += _ =>
            {
                ShowRing(health.transform.position, 2.4f, levelUpColor, 24);
                sounds.Play(SoundId.CardChosen);
                Haptics.Play(HapticStrength.Light);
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
                // Hits by the boss are felt more than a bite.
                bool hard = amount >= health.Maximum * 0.08f;
                view.Shake(hard ? 0.7f : 0.25f);
                if (hard) Slow(0.08f, 0.07f);
                sounds.Play(SoundId.HeroHurt);
                Haptics.Play(hard ? HapticStrength.Heavy : HapticStrength.Light);
            };
            health.Revived += () =>
            {
                ShowRing(health.transform.position, 7, levelUpColor, 40);
                view.Shake(0.5f);
                sounds.Play(SoundId.HeroRevive);
                Haptics.Play(HapticStrength.Medium);
            };
            health.Died += () =>
            {
                view.Shake(1);
                Splash(health.transform.position + Vector3.up, heroHurtColor, splashParticles * 3);
                Slow(0.3f, 0.7f);
                sounds.Play(SoundId.HeroDeath);
                sounds.SetIntensity(0);
                Haptics.Play(HapticStrength.Heavy);
            };
        }

        public void PlayDenied() => sounds.Play(SoundId.Denied);
        /// <summary>A frog can reach its next level.</summary>
        public void PlayOffer() => sounds.Play(SoundId.PageOpen);

        public void ShowFrogLevel(Vector3 position)
        {
            ShowRing(position, 2.2f, levelUpColor, 24);
            sounds.Play(SoundId.LevelUp);
            Haptics.Play(HapticStrength.Medium);
        }

        public void PlayTongue() => sounds.Play(SoundId.TongueAttack);
        public void PlayThrow() => sounds.Play(SoundId.Throw);
        public void PlayFreeze() => sounds.Play(SoundId.Freeze);

        public void ShowSlash(Vector3 position, Quaternion rotation, float reach, float arc, Color color)
        {
            slashes.Get().Play(position + Vector3.up * 0.9f, rotation, reach, arc, 1, color, releaseSlash);
            sounds.Play(SoundId.BladeStorm);
        }

        public void ShowSparks(Vector3 position, Color color, int count) => Splash(position, color, count);

        public void ShowShout(Vector3 position, float radius, Color color)
        {
            ShowRing(position, radius, color, 24);
            ShowRing(position, radius * 0.6f, Color.white, 0);
            view.Shake(0.5f);
            sounds.Play(SoundId.WarCry);
            Haptics.Play(HapticStrength.Light);
        }

        /// <summary>Three huge cuts and a wave across the whole screen.</summary>
        public void ShowGodSlash(Vector3 position, float radius, Color color)
        {
            for (int i = 0; i < 3; i++) ShowSlash(position, Quaternion.Euler(0, 40 + i * 120, 0), radius * (1 - i * 0.18f), 230, color);
            ShowRing(position, radius, color, 60);
            view.Shake(1);
            Slow(0.1f, 0.12f);
            Haptics.Play(HapticStrength.Heavy);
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
            sounds.Play(SoundId.Explosion);
        }

        private void OnBossActed(BossAction action, Vector3 position, float size, Quaternion rotation)
        {
            switch (action)
            {
                case BossAction.Slam: Hit(SoundId.BossSlam, position, size, 30, 0.8f, HapticStrength.Heavy); break;
                case BossAction.Quake:
                    Hit(SoundId.BossQuake, position, size, 40, 0.9f, HapticStrength.Heavy);
                    ShowRing(position, size * 0.55f, Color.white, 0);
                    break;
                case BossAction.Burst: Hit(SoundId.BossBurst, position, size, 40, 0.8f, HapticStrength.Heavy); break;
                case BossAction.Enraged:
                    Hit(SoundId.BossRoar, position, size, 40, 1, HapticStrength.Heavy);
                    Slow(0.25f, 0.35f);
                    break;
                case BossAction.Shriek:
                    Hit(SoundId.BossShriek, position, size, 0, 0.7f, HapticStrength.Medium);
                    ShowRing(position, size * 0.7f, Color.white, 0);
                    break;
                case BossAction.Impact: Hit(SoundId.BossImpact, position, size, 8, 0.2f, HapticStrength.Light); break;
                case BossAction.Slice:
                    slashes.Get().Play(position + Vector3.up * 0.9f, rotation, size, 150, 1, dangerColor, releaseSlash);
                    view.Shake(0.3f);
                    sounds.Play(SoundId.BossSlice);
                    Feel(position, HapticStrength.Medium);
                    break;
                case BossAction.Stunned:
                    ShowRing(position, size * 1.6f, Color.white, 20);
                    view.Shake(0.5f);
                    Slow(0.2f, 0.14f);
                    sounds.Play(SoundId.BossStunned);
                    Haptics.Play(HapticStrength.Medium);
                    break;
                case BossAction.Summon:
                    ShowRing(position, size, dangerColor, 16);
                    sounds.Play(SoundId.BossRoar);
                    break;
                case BossAction.Shoot:
                    view.Shake(0.2f);
                    Puff(position, 12, SoundId.BossShoot);
                    break;
                case BossAction.Charge: Puff(position, 14, SoundId.BossCharge); break;
                case BossAction.Leap: Puff(position, 18, SoundId.BossFly); break;
                case BossAction.Fly: Puff(position, 24, SoundId.BossFly); break;
                case BossAction.Dive: Puff(position, 14, SoundId.BossDive); break;
                case BossAction.Sting: Puff(position, 4, SoundId.BossShoot); break;
                case BossAction.Web: Puff(position, 12, SoundId.BossWeb); break;
                case BossAction.Roll: Puff(position, 24, SoundId.BossRoll); break;
                case BossAction.Burrow:
                    view.Shake(0.3f);
                    Splash(position + Vector3.up * 0.3f, dustColor, 26);
                    sounds.Play(SoundId.BossBurrow);
                    break;
                case BossAction.Dust:
                    Splash(position + Vector3.up * 0.2f, dustColor, 4);
                    sounds.Play(SoundId.BossDust);
                    break;
            }
        }

        private void Hit(SoundId sound, Vector3 position, float size, int particles, float shake, HapticStrength strength)
        {
            ShowRing(position, size, dangerColor, particles);
            view.Shake(shake);
            sounds.Play(sound);
            Feel(position, strength);
        }

        private void Puff(Vector3 position, int particles, SoundId sound)
        {
            Splash(position + Vector3.up, Color.white, particles);
            sounds.Play(sound);
        }

        /// <summary>Only what happens near the hero is felt.</summary>
        private void Feel(Vector3 position, HapticStrength strength)
        {
            if ((position - hero.position).sqrMagnitude < 11 * 11) Haptics.Play(strength);
        }

        private void OnEnemyHurt(Enemy enemy, DamageInfo hit)
        {
            bool resisted = hit.blocked || hit.bubble == BubbleEffect.Resisted;
            float size = (hit.critical ? 1.5f : 1) * (resisted ? 0.75f : hit.bubble == BubbleEffect.Weak ? 1.35f : 1);
            ShowNumber(hit.amount, enemy.Position, resisted ? resistedColor : hit.critical ? criticalColor : palette.GetColor(hit.kind), size);
            if (hit.blocked)
            {
                Splash(enemy.Position - hit.direction.normalized * enemy.Data.bodyRadius + Vector3.up * 0.9f, resistedColor, 5);
                sounds.Play(SoundId.ArmorBlock);
                return;
            }
            if (hit.critical)
            {
                view.Shake(0.18f);
                sounds.Play(SoundId.CriticalHit);
            }
            if (!enemy.IsAlive) return;
            Splash(enemy.Position + Vector3.up * 0.7f, Color.white, 3);
            sounds.Play(hit.kind == AttackKind.Sword ? SoundId.SwordHit : SoundId.BugTap);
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
