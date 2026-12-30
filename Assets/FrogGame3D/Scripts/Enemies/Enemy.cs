using UnityEngine;

namespace FroggedUp
{
    /// <summary>One bug in the pond. EnemySystem moves it and decides what happens; this holds its state and its look.</summary>
    public class Enemy : MonoBehaviour
    {
        private const float DeathSeconds = 0.38f;
        private const float KnockbackFade = 9f;
        private const float FrozenDamage = 1.5f;
        private const float GoldenCoins = 3, GoldenGiantCoins = 1.5f;
        private static readonly Color GoldTint = new Color(1.45f, 1.1f, 0.18f, 0.9f), GiantGoldTint = new Color(1.45f, 1.1f, 0.18f, 0.35f), IceTint = new Color(0.85f, 1.3f, 1.5f, 0.88f),
            ChillTint = new Color(0.7f, 1.1f, 1.5f, 0.45f);

        [SerializeField] private Transform visual;
        [SerializeField] private RendererFlash flash;
        [Tooltip("Only for special bugs that do not simply walk and bite.")]
        [SerializeField] private EnemyBrain brain;

        [Header("Hovering")]
        [SerializeField, Min(0)] private float hoverHeight = 0.45f;
        [SerializeField, Min(0)] private float bobHeight = 0.1f;
        [SerializeField, Min(0)] private float bobRate = 1.3f;
        [Tooltip("How much a hit squashes it. Heavy bugs hardly react.")]
        [SerializeField, Range(0, 1)] private float hitReaction = 1f;
        [Tooltip("Seconds a new bug takes to grow to full size.")]
        [SerializeField, Min(0.01f)] private float appearSeconds = 0.3f;

        private static int lastSpawnId;

        private float age, phase, squash, deathAge, spin;
        private float attackCooldown, windup, lunge, frozenLeft;
        private bool windingUp;
        private float resistedDamage, weakDamage;
        private int weakReward;
        private Vector3 deathVelocity;

        public EnemyData Data { get; private set; }
        /// <summary>Null for the normal swarm.</summary>
        public EnemyBrain Brain => brain;
        public float MaximumHealth { get; private set; }
        /// <summary>Hits cannot take it below this many points. 0 = normal.</summary>
        public float HealthFloor { get; set; }
        /// <summary>Multiplies the damage it deals.</summary>
        public float DamageScale { get; private set; }
        /// <summary>Extra height and forward tilt in degrees, set by a brain every frame.</summary>
        public float Lift { get; set; }
        public float Tilt { get; set; }
        /// <summary>Extra distance to the front.</summary>
        public float Shift { get; set; }
        /// <summary>Under the ground, where no attack finds it.</summary>
        public bool IsHidden { get; set; }
        /// <summary>On the ground. Kept here because reading a transform is slow with hundreds of bugs.</summary>
        public Vector3 Position { get; private set; }
        public float Speed { get; private set; }
        public float Health { get; private set; }
        public bool IsAlive => Health > 0;
        public bool IsFrozen => frozenLeft > 0 && !Data.isGiant;
        /// <summary>Hit by frost. Giants are only slowed by it.</summary>
        public bool IsChilled => frozenLeft > 0;
        public bool IsGolden { get; private set; }
        public int CoinReward => Mathf.RoundToInt(Data.coins * (!IsGolden ? 1 : Data.isGiant ? GoldenGiantCoins : GoldenCoins));
        /// <summary>Movement from the last hits, in units per second.</summary>
        public Vector3 Knockback { get; private set; }
        /// <summary>New on every reuse, so holders of an old reference can tell the bug was recycled.</summary>
        public int SpawnId { get; private set; }

        /// <summary>Resists one attack and is weak to another. Grown by the swarm.</summary>
        public bool HasBubble { get; private set; }
        public AttackKind Resisted { get; private set; }
        public AttackKind Weakness { get; private set; }
        /// <summary>What hit it last, and whether that was its weak point.</summary>
        public AttackKind LastHit { get; private set; }
        public bool DiedByWeakness { get; private set; }
        /// <summary>Multiplies experience and coins.</summary>
        public int RewardFactor => DiedByWeakness ? weakReward : 1;

        public void GrowBubble(AttackKind resisted, float resistedFactor, AttackKind weakness, float weakFactor, int reward)
        {
            HasBubble = true;
            Resisted = resisted;
            Weakness = weakness;
            resistedDamage = resistedFactor;
            weakDamage = weakFactor;
            weakReward = reward;
        }

        public BubbleEffect GetBubbleEffect(AttackKind kind) => !HasBubble ? BubbleEffect.None
            : kind == Resisted ? BubbleEffect.Resisted : kind == Weakness ? BubbleEffect.Weak : BubbleEffect.None;

        /// <summary>Throws it in a direction without hurting it, in units per second.</summary>
        public void Push(Vector3 velocity)
        {
            velocity.y = 0;
            Knockback = velocity * (1 - Data.knockbackResistance);
        }

        /// <summary>1 = normal. Cold bugs are brittle, and special bugs can resist some attacks.</summary>
        public float GetDamageFactor(AttackKind kind, Vector3 direction) => (IsChilled ? FrozenDamage : 1) * (brain != null ? brain.GetDamageFactor(kind, direction) : 1)
            * GetBubbleEffect(kind) switch { BubbleEffect.Resisted => resistedDamage, BubbleEffect.Weak => weakDamage, _ => 1 };

        public void Spawn(EnemyData data, Vector3 position, Quaternion rotation, float healthFactor, float damageFactor, float speedFactor)
        {
            Data = data;
            SpawnId = ++lastSpawnId;
            Health = MaximumHealth = data.maximumHealth * healthFactor;
            DamageScale = damageFactor;
            HealthFloor = 0;
            Lift = Tilt = Shift = 0;
            IsHidden = false;
            Speed = data.moveSpeed * speedFactor * Random.Range(1 - data.speedVariation, 1 + data.speedVariation);
            Knockback = Vector3.zero;
            age = squash = lunge = windup = frozenLeft = 0;
            windingUp = IsGolden = HasBubble = DiedByWeakness = false;
            // Not in step with the others.
            attackCooldown = Random.Range(0, data.attackInterval * 0.5f);
            phase = Random.value * Mathf.PI * 2;
            flash.Clear();
            visual.localRotation = Quaternion.identity;
            Place(position, rotation);
            Animate(0);
        }

        public void Place(Vector3 position, Quaternion rotation)
        {
            Position = position;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Stops the bug for a while and makes it take more damage.</summary>
        public void Freeze(float seconds)
        {
            if (!IsAlive) return;
            frozenLeft = Mathf.Max(frozenLeft, seconds);
            if (IsFrozen) windingUp = false;
            ShowState();
        }

        /// <summary>Lowers its health to a share without a hit. Never kills.</summary>
        public void Tire(float share)
        {
            if (IsAlive) Health = Mathf.Min(Health, Mathf.Max(1, HealthFloor, MaximumHealth * share));
        }

        /// <summary>Turns the bug to gold: it drops three times the coins, whoever kills it.</summary>
        public void Gild()
        {
            if (!IsAlive) return;
            IsGolden = true;
            ShowState();
        }

        private void ShowState() => flash.SetState(IsFrozen ? IceTint : IsChilled ? ChillTint : IsGolden ? (Data.isGiant ? GiantGoldTint : GoldTint) : Color.clear, IsFrozen);

        /// <summary>Called by EnemySystem, which also reports the hit and removes dead bugs.</summary>
        internal void ApplyDamage(in DamageInfo hit)
        {
            Health = HealthFloor > 0 ? Mathf.Max(Mathf.Min(Health, HealthFloor), Health - hit.amount) : Health - hit.amount;
            LastHit = hit.kind;
            DiedByWeakness = !IsAlive && hit.bubble == BubbleEffect.Weak;
            flash.Play();
            squash = 1;
            Vector3 push = hit.direction;
            push.y = 0;
            push = push.normalized * hit.knockback;
            Knockback = push * (1 - Data.knockbackResistance);
            if (!Data.isGiant) windingUp = false;
            if (IsAlive) return;
            deathAge = 0;
            deathVelocity = push * 0.6f + Vector3.up * 5;
            spin = Random.Range(500f, 900f) * (Random.value < 0.5f ? -1 : 1);
        }

        /// <summary>Counts towards the next bite. Returns true at the moment it lands.</summary>
        internal bool TickAttack(bool inReach, float deltaTime)
        {
            if (IsFrozen) return false;
            attackCooldown -= deltaTime;
            if (windingUp)
            {
                windup += deltaTime;
                if (windup < Data.attackWindup) return false;
                windingUp = false;
                attackCooldown = Data.attackInterval;
                lunge = 1;
                return inReach;
            }
            if (inReach && attackCooldown <= 0)
            {
                windingUp = true;
                windup = 0;
            }
            return false;
        }

        internal void Animate(float deltaTime)
        {
            if (IsChilled)
            {
                frozenLeft -= deltaTime;
                if (!IsChilled) ShowState();
            }
            // A frozen bug hangs still in the air, but one that has just appeared still grows.
            if (!IsFrozen || age < appearSeconds) age += deltaTime;
            Knockback *= Mathf.Exp(-KnockbackFade * deltaTime);
            flash.Tick(deltaTime);
            squash = Mathf.MoveTowards(squash, 0, deltaTime * 6);
            lunge = Mathf.MoveTowards(lunge, 0, deltaTime * 5);

            // Pulls back, then snaps forward.
            float pull = windingUp ? Mathf.Clamp01(windup / Data.attackWindup) : 0;
            float forward = lunge * 0.55f - pull * 0.4f;
            visual.localPosition = new Vector3(0, hoverHeight + Mathf.Sin(age * bobRate * Mathf.PI * 2 + phase) * bobHeight + pull * 0.2f + Lift, forward + Shift);
            visual.localRotation = Quaternion.Euler(lunge * 25 - pull * 25 - squash * hitReaction * 30 + Tilt, 0, 0);
            float size = Mathf.Max(0.01f, FrogGame.Easing.OutBack(Mathf.Clamp01(age / appearSeconds)));
            visual.localScale = new Vector3(1 + squash * hitReaction * 0.3f, 1 - squash * hitReaction * 0.3f, 1 + squash * hitReaction * 0.3f) * size;
        }

        /// <summary>Tumbles through the air. Returns true when it is over.</summary>
        internal bool AnimateDeath(float deltaTime)
        {
            deathAge += deltaTime;
            flash.Tick(deltaTime);
            deathVelocity += Vector3.down * (16 * deltaTime);
            transform.position += deathVelocity * deltaTime;
            visual.Rotate(spin * deltaTime, spin * 0.4f * deltaTime, 0, Space.Self);
            float t = Mathf.Clamp01(deathAge / DeathSeconds);
            visual.localScale = Vector3.one * Mathf.Max(0.01f, 1.15f * (1 - t * t));
            return deathAge >= DeathSeconds;
        }
    }
}
