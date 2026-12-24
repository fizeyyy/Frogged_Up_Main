using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>One living frog: ages, picks targets and attacks with its tongue.</summary>
    public class FrogController : MonoBehaviour, IPrey
    {
        private const float DeathDuration = 0.8f;
        private const float SpawnDuration = 0.45f;

        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private FrogTongue tongue;
        [SerializeField] private WorldBar lifeBar;

        [Tooltip("The mouth's place relative to the body, for a frog of size 1 facing right.")]
        [SerializeField] private Vector2 mouthOffset = new Vector2(0.55f, -0.17f);

        [Header("Flinging")]
        [Tooltip("Drawn behind the frog while it flies.")]
        [SerializeField] private TrailRenderer trail;
        [Tooltip("Damage of a flung frog compared with its tongue.")]
        [SerializeField, Min(0)] private float flingDamage = 3f;
        [Tooltip("Extra fling damage every time the frog is batted back up. 0.5 = +50%.")]
        [SerializeField, Min(0)] private float batBonus = 0.5f;
        [Tooltip("Extra coins for each further hit of the same flight. 0.25 = +25%.")]
        [SerializeField, Min(0)] private float comboReward = 0.25f;
        [SerializeField, Min(1)] private float maximumComboReward = 5f;
        [Tooltip("Seconds a frog is dizzy after landing. It cannot attack or be flung.")]
        [SerializeField, Min(0)] private float dizzySeconds = 2.5f;

        private enum State { Waiting, Extending, Retracting, Dying, Flying, Dizzy }

        private FrogManager manager;
        private UpgradeManager upgrades;
        private BugSpawner spawner;
        private PondView pond;
        private CombatEffects effects;
        private ParticleSystem aura;

        private State state;
        private BugController target, caught;
        private int targetSpawnId;
        private double reserved;
        private Vector3 tipPosition, aimPosition;
        private float cooldown, age, stateTime, recoil;
        private readonly HashSet<int> flightHits = new HashSet<int>();
        private Vector2 velocity;
        private int combo, bats, attackCount;
        private float flightPower, throwLeft;
        private double attackDamage;
        private bool hadSecondWind;
        private float hurt;

        public FrogData Data { get; private set; }
        public FrogSlot Slot { get; private set; }
        public float LifeFraction { get; private set; }
        public double BugsEaten { get; private set; }
        public double CoinsEarned { get; private set; }
        public bool IsAlive => gameObject.activeInHierarchy && state != State.Dying;
        public bool IsAirborne => IsAlive && state == State.Flying;
        public bool CanFling => IsAlive && state != State.Flying && state != State.Dizzy && age >= SpawnDuration;
        /// <summary>True once a flung frog stops rising, so batting it needs timing.</summary>
        public bool CanBeBatted => IsAirborne && velocity.y < 2f;
        /// <summary>Only the top frog of a stack can be reached.</summary>
        public bool CanBeBitten => IsAlive && state != State.Flying && Slot.Count > 0 && Slot.Frogs[Slot.Count - 1] == this;
        public Vector3 HeadPosition => transform.position + Vector3.up * (0.45f * Data.visualScale);
        public Vector3 MouthPosition => tongue.transform.position;

        public double Damage => upgrades.GetStat(StatType.FrogDamage, Data.baseDamage);
        public float AttackInterval => Data.attackInterval / AttackSpeed;
        public float Range => (float)upgrades.GetStat(StatType.FrogRange, Data.attackRange);
        public float MaximumLifespan => (float)upgrades.GetStat(StatType.FrogLifespan, Data.maximumLifespan);
        public float RemainingLifespan => LifeFraction * MaximumLifespan;
        /// <summary>Typical seconds per attack, including tongue travel when that is the slower part.</summary>
        public float AverageAttackCycle => Data.power == FrogPower.Shuriken
            ? AttackInterval : Mathf.Max(AttackInterval, 1.2f * Range / TongueSpeed);

        private float AttackSpeed => Mathf.Max(0.01f, (float)upgrades.GetStat(StatType.FrogAttackSpeed, 1) * manager.SpeedBoost);
        // The tongue speeds up with the fire rate so that the upgrade keeps its full effect.
        private float TongueSpeed => Data.tongueSpeed * AttackSpeed;

        public void Spawn(FrogManager owner, FrogSlot slot, FrogData data, UpgradeManager upgradeManager,
            BugSpawner bugSpawner, PondView pondView, CombatEffects combatEffects, SaveData.Frog saved)
        {
            manager = owner;
            Slot = slot;
            Data = data;
            upgrades = upgradeManager;
            spawner = bugSpawner;
            pond = pondView;
            effects = combatEffects;
            attackCount = 0;
            hadSecondWind = false;
            throwLeft = hurt = 0;

            LifeFraction = saved != null ? Mathf.Clamp(saved.lifeFraction, 0.001f, 1) : 1;
            BugsEaten = saved?.bugsEaten ?? 0;
            CoinsEarned = saved?.coinsEarned ?? 0;

            state = State.Waiting;
            target = caught = null;
            reserved = 0;
            cooldown = Random.Range(0.3f, 0.6f);
            age = stateTime = recoil = 0;

            body.sprite = data.frogSprite;
            body.color = Color.white;
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.zero;
            tongue.Setup(data);
            trail.emitting = false;
            trail.Clear();
            // Until the first attack, look towards the middle of the pond.
            Face(pond.PlayArea.center.x);
            lifeBar.gameObject.SetActive(true);
            lifeBar.SetFill(LifeFraction);

            if (aura != null) Destroy(aura.gameObject);
            aura = data.auraEffect != null ? Instantiate(data.auraEffect, transform) : null;
        }

        /// <summary>Turns the frog, and its mouth, towards a world x position.</summary>
        private void Face(float x)
        {
            bool left = x < Slot.transform.position.x;
            body.flipX = left;
            tongue.transform.localPosition = new Vector3(left ? -mouthOffset.x : mouthOffset.x, mouthOffset.y, 0) * Data.visualScale;
        }

        public void SetSortingOrder(int order) => body.sortingOrder = order;

        /// <summary>Squashes the frog as it lands on the dock or another frog. 0 = gentle, 1 = hard.</summary>
        public void Land(float strength) => recoil = Mathf.Max(recoil, strength);

        public void RegisterKill(double coins)
        {
            BugsEaten++;
            CoinsEarned += coins;
        }

        public void TakeBite(float damage, BugData bug)
        {
            if (!CanBeBitten) return;
            hurt = 1;
            manager.HandleBitten(this, damage);
            LoseLifespan(damage);
        }

        public void LoseLifespan(float seconds)
        {
            if (!IsAlive) return;
            LifeFraction -= seconds / MaximumLifespan;
            if (LifeFraction <= 0 && !hadSecondWind && upgrades.HasPerk(UpgradePerk.SecondWind))
            {
                hadSecondWind = true;
                LifeFraction = 0.4f;
                effects.Ring(transform.position, 1.2f, new Color(0.6f, 1f, 0.5f));
            }
            if (LifeFraction > 0) lifeBar.SetFill(LifeFraction);
            else Die();
        }

        public void Die()
        {
            if (state == State.Dying) return;
            trail.emitting = false;
            LifeFraction = 0;
            EndAttack();
            state = State.Dying;
            stateTime = 0;
            lifeBar.gameObject.SetActive(false);
            if (aura != null) aura.Stop();
            manager.HandleDied(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            LoseLifespan(dt);
            if (state == State.Dying)
            {
                AnimateDeath(dt);
                return;
            }

            if (state == State.Flying)
            {
                Fly(dt);
                return;
            }

            // Attacks that were already waiting speed up with a War Cry, too.
            cooldown = Mathf.Min(cooldown - dt * manager.Hype, AttackInterval);
            switch (state)
            {
                case State.Waiting: if (cooldown <= 0) TryAttack(); break;
                case State.Extending: Extend(dt); break;
                case State.Retracting: Retract(dt); break;
                case State.Dizzy: Recover(dt); break;
            }
            Animate(dt);
        }

        private void TryAttack()
        {
            target = FrogTargeting.Select(spawner.ActiveBugs, MouthPosition, Range, Data.targeting, pond.PlayArea);
            if (target == null)
            {
                cooldown = 0.1f;
                return;
            }

            attackCount++;
            bool powerful = attackCount % 4 == 0 && upgrades.HasPerk(UpgradePerk.PowerLick);
            attackDamage = Damage * (powerful ? 3 : 1);
            if (Data.power == FrogPower.Shuriken)
            {
                Throw(target.transform.position, powerful);
                return;
            }
            // Tongues grow with the damage upgrades.
            float growth = (float)System.Math.Log(Damage / System.Math.Max(0.01, Data.baseDamage), 2);
            tongue.SetThickness(Mathf.Min(2.2f, 1 + 0.25f * Mathf.Max(0, growth)) * (powerful ? 1.8f : 1));

            targetSpawnId = target.SpawnId;
            reserved = attackDamage;
            target.ReserveDamage(reserved);
            aimPosition = target.transform.position;
            Face(aimPosition.x);
            tipPosition = MouthPosition;
            cooldown = AttackInterval;
            state = State.Extending;
            recoil = 1;
            if (Data.attackSprite != null) body.sprite = Data.attackSprite;
            manager.HandleAttacked(this);
        }

        private void Throw(Vector3 at, bool powerful)
        {
            Face(at.x);
            cooldown = AttackInterval;
            recoil = 1;
            throwLeft = 0.2f;
            if (Data.attackSprite != null) body.sprite = Data.attackSprite;
            Vector2 direction = at - MouthPosition;
            effects.ThrowShuriken(this, MouthPosition, direction, attackDamage, AttackMethod.Tongue);
            // The power shot is a fan of three.
            for (int side = -1; powerful && side <= 1; side += 2)
                effects.ThrowShuriken(this, MouthPosition, Quaternion.Euler(0, 0, side * 14) * direction, attackDamage, AttackMethod.Tongue);
            TryDoubleAttack();
            target = null;
            manager.HandleAttacked(this);
        }

        private void TryDoubleAttack()
        {
            if (upgrades.HasPerk(UpgradePerk.DoubleLick) && Random.value < 0.25f) cooldown = 0.08f;
        }

        private bool TargetValid => target != null && target.SpawnId == targetSpawnId && target.IsAlive;

        private void Extend(float dt)
        {
            if (TargetValid) aimPosition = target.transform.position;
            tipPosition = Vector3.MoveTowards(tipPosition, aimPosition, TongueSpeed * dt);
            tongue.Show(tipPosition);
            if ((tipPosition - aimPosition).sqrMagnitude > 0.0025f) return;

            if (TargetValid) Hit(target);
            else cooldown *= 0.25f; // Someone else got the bug first: try again soon.
            ReleaseReservation();
            state = State.Retracting;
        }

        private void Hit(BugController bug)
        {
            double damage = attackDamage;
            TryDoubleAttack();
            foreach (FrogAbility ability in Data.abilities)
            {
                if (ability.type == FrogAbilityType.CriticalHit && Random.value < ability.chance) damage *= ability.value;
                if (ability.type == FrogAbilityType.DoubleStrike && Random.value < ability.chance) cooldown = 0;
            }

            Vector3 position = bug.transform.position;
            int hitId = bug.SpawnId;
            effects.BeforeHit(Data.power, position);
            if (upgrades.HasPerk(UpgradePerk.Knockback)) bug.Knock(0.7f);
            if (bug.TakeDamage(damage, this, AttackMethod.Tongue))
            {
                caught = bug;
                caught.AttachTo(tongue.Tip);
            }
            effects.AfterHit(Data.power, this, hitId, position, damage, AttackMethod.Tongue);

            foreach (FrogAbility ability in Data.abilities)
                if (ability.type == FrogAbilityType.SplashDamage && Random.value < ability.chance)
                    Splash(position, damage * ability.value, ability.radius);
        }

        private void Splash(Vector3 center, double damage, float radius)
        {
            // Backwards, because killed bugs leave the list.
            for (int i = spawner.ActiveBugs.Count - 1; i >= 0; i--)
            {
                BugController bug = spawner.ActiveBugs[i];
                if (bug != target && !bug.Data.ignoredByFrogs && (bug.transform.position - center).sqrMagnitude <= radius * radius)
                    bug.TakeDamage(damage, this, AttackMethod.Tongue);
            }
        }

        private void Retract(float dt)
        {
            tipPosition = Vector3.MoveTowards(tipPosition, MouthPosition, TongueSpeed * dt);
            tongue.Show(tipPosition);
            if ((tipPosition - MouthPosition).sqrMagnitude > 0.0025f) return;

            if (caught != null)
            {
                recoil = 0.7f;
                manager.HandleSwallowed(this);
            }
            EndAttack();
            state = State.Waiting;
        }

        /// <summary>Flings the frog off the dock. Does nothing while it is dizzy or already flying.</summary>
        public void Launch(Vector2 direction, float power = 1)
        {
            if (!CanFling) return;
            EndAttack();
            state = State.Flying;
            combo = bats = 0;
            flightPower = power;
            manager.HandleFlung(this);
            SetSortingOrder(22);
            lifeBar.gameObject.SetActive(false);
            trail.Clear();
            trail.emitting = true;
            StartFlight(direction);
        }

        /// <summary>The main frog hits this falling frog back towards the bugs, harder every time.</summary>
        public void Bat()
        {
            if (!CanBeBatted) return;
            bats++;
            Vector2 position = transform.position;
            Vector2 direction = new Vector2(Random.Range(-0.4f, 0.4f), 1);
            float nearest = float.MaxValue;
            foreach (BugController bug in spawner.ActiveBugs)
            {
                Vector2 offset = (Vector2)bug.transform.position - position;
                if (!bug.IsAlive || offset.y < 1 || offset.sqrMagnitude >= nearest) continue;
                nearest = offset.sqrMagnitude;
                direction = offset;
            }
            StartFlight(FrogFlight.ClampDirection(direction));
            manager.HandleBatted(this);
        }

        private void StartFlight(Vector2 direction)
        {
            velocity = direction * FrogFlight.LaunchSpeed(pond.PlayArea);
            flightHits.Clear();
            Sprite flying = Data.flySprite != null ? Data.flySprite : Data.attackSprite;
            if (flying != null) body.sprite = flying;
        }

        private void Fly(float dt)
        {
            Rect area = pond.PlayArea;
            Vector2 position = transform.position;
            // Short steps, so a slow frame cannot carry the frog through a bug.
            for (float left = dt; left > 0; left -= 0.0125f)
            {
                // After a bounce the same bug can be hit again.
                if (FrogFlight.Step(ref position, ref velocity, area, Mathf.Min(left, 0.0125f))) flightHits.Clear();
                HitBugs(ref position);
                if (FrogFlight.HasLanded(position, velocity, area))
                {
                    transform.position = position;
                    LandOnDock();
                    return;
                }
            }
            transform.position = position;
            body.flipX = velocity.x < 0;
            visual.Rotate(0, 0, (velocity.x < 0 ? 720 : -720) * dt);
            // Every bat makes the frog bigger and hotter.
            float heat = Mathf.Min(1, bats / 4f);
            visual.localScale = Vector3.one * (Data.visualScale * (1.1f + 0.4f * heat));
            body.color = Color.Lerp(Color.white, new Color(1, 0.6f, 0.35f), heat * 0.7f);
            trail.startColor = Color.Lerp(new Color(1, 1, 1, 0.7f), new Color(1, 0.45f, 0.1f, 0.9f), heat);
        }

        private void HitBugs(ref Vector2 position)
        {
            // Backwards, because killed bugs leave the list.
            for (int i = spawner.ActiveBugs.Count - 1; i >= 0; i--)
            {
                // Powers can kill several bugs at once.
                if (i >= spawner.ActiveBugs.Count) continue;
                BugController bug = spawner.ActiveBugs[i];
                Vector2 offset = position - (Vector2)bug.transform.position;
                float reach = 0.45f + bug.TapRadius * 0.7f;
                if (offset.sqrMagnitude > reach * reach || !flightHits.Add(bug.SpawnId)) continue;

                combo++;
                float cash = upgrades.HasPerk(UpgradePerk.ComboCash) ? 2 : 1;
                float reward = Mathf.Min(1 + (maximumComboReward - 1) * cash, 1 + comboReward * cash * (combo - 1));
                Vector3 hitPosition = bug.transform.position;
                bool large = bug.Data.visualScale > 1.5f;
                double damage = Damage * flingDamage * flightPower * (1 + batBonus * bats);
                int hitId = bug.SpawnId;
                effects.BeforeHit(Data.power, hitPosition);
                bool killed = bug.TakeDamage(damage, this, AttackMethod.Fling, reward);
                effects.AfterHit(Data.power, this, hitId, hitPosition, damage * 0.6, AttackMethod.Fling);
                manager.HandleFlingHit(hitPosition, combo);
                // Small bugs are ploughed through; the frog bounces off anything big that survives.
                if (killed || !large) continue;
                velocity = offset.normalized * (velocity.magnitude * 0.8f);
            }
        }

        private void LandOnDock()
        {
            trail.emitting = false;
            state = State.Dizzy;
            stateTime = 0;
            body.sprite = Data.frogSprite;
            visual.localRotation = Quaternion.identity;
            Slot = manager.FindLandingSlot(transform.position.x);
            Slot.Catch(this, -velocity.y);
            lifeBar.gameObject.SetActive(true);
            Face(pond.PlayArea.center.x);
        }

        private void Recover(float dt)
        {
            stateTime += dt;
            bool done = stateTime >= dizzySeconds || upgrades.HasPerk(UpgradePerk.IronStomach);
            float sway = done ? 0 : Mathf.Sin(stateTime * 9) * 14 * (1 - stateTime / dizzySeconds);
            visual.localRotation = Quaternion.Euler(0, 0, sway);
            if (!done) return;
            state = State.Waiting;
            cooldown = 0;
        }

        private void EndAttack()
        {
            ReleaseReservation();
            if (caught != null) caught.FinishCatch();
            caught = null;
            target = null;
            tongue.Hide();
            body.sprite = Data.frogSprite;
        }

        private void ReleaseReservation()
        {
            if (reserved > 0 && target != null && target.SpawnId == targetSpawnId) target.ReleaseDamage(reserved);
            reserved = 0;
        }

        private void Animate(float dt)
        {
            float pop = age < SpawnDuration ? Easing.OutBack(age / SpawnDuration) : 1;
            recoil = Mathf.MoveTowards(recoil, 0, dt * 4);
            float squash = Mathf.Sin(age * 2.6f) * 0.03f - recoil * 0.14f;
            visual.localScale = new Vector3(1 - squash, 1 + squash, 1) * (Data.visualScale * pop);

            if (state == State.Waiting && Data.idleFrames != null && Data.idleFrames.Length > 0)
                body.sprite = Data.idleFrames[(int)(age * Data.idleFramesPerSecond) % Data.idleFrames.Length];

            if (throwLeft > 0 && (throwLeft -= dt) <= 0) body.sprite = Data.frogSprite;

            // Red during a War Cry; old frogs turn a little grey as a warning.
            Color healthy = manager.SpeedBoost > 1 ? new Color(1f, 0.62f, 0.55f) : Color.white;
            body.color = Color.Lerp(healthy, new Color(0.65f, 0.68f, 0.72f), Mathf.InverseLerp(0.15f, 0f, LifeFraction));
            hurt = Mathf.MoveTowards(hurt, 0, dt * 4);
            body.color = Color.Lerp(body.color, new Color(1f, 0.3f, 0.3f), hurt);
        }

        private void AnimateDeath(float dt)
        {
            stateTime += dt;
            float t = Mathf.Clamp01(stateTime / DeathDuration);
            visual.localRotation = Quaternion.Euler(0, 0, 180 * Easing.OutCubic(Mathf.Clamp01(t * 1.8f)));
            visual.localPosition = new Vector3(0, Mathf.Sin(t * Mathf.PI) * 0.5f + t * 0.6f, 0);
            visual.localScale = Vector3.one * (Data.visualScale * (1 - 0.4f * t));
            body.color = new Color(0.75f, 0.8f, 0.85f, 1 - t * t);
            if (t >= 1) manager.Recycle(this);
        }
    }
}
