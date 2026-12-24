using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>One bug: movement, health and its hit, caught and death animations.</summary>
    public class BugController : MonoBehaviour
    {
        private const float DeathDuration = 0.28f;
        private const float GildedReward = 3, GildedGiantReward = 1.5f, FrozenDamage = 1.5f;
        private static readonly Color GildedColor = new Color(1f, 0.82f, 0.2f);
        private const float BaseTapRadius = 0.75f;
        /// <summary>Height above the bottom of the pond from which a bug flies straight at a frog.</summary>
        private const float HuntHeight = 6.5f;
        private const float FirstBiteDelay = 0.5f;

        [SerializeField] private Transform visual;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private WorldBar healthBar;
        [SerializeField] private BugBubble bubble;
        [Tooltip("Block of ice drawn over a frozen bug.")]
        [SerializeField] private SpriteRenderer ice;
        [Tooltip("Golden glow behind a bug that was turned to gold.")]
        [SerializeField] private SpriteRenderer goldGlow;

        private enum State { Alive, Caught, Dying }

        private static int lastSpawnId;

        private BugSpawner spawner;
        private State state;
        private Rect area;
        // The swarm that gave this bug its bubble, or null without one.
        private SwarmManager swarm;
        private AttackMethod resisted, weakness;
        private Transform holder;
        private double reservedDamage;
        private bool gilded;
        private float frozenLeft, heldLeft;
        private bool hunting;
        private IPrey prey;
        // Where this bug sits compared with the top of the frog's head, so that several do not overlap.
        private Vector3 perch;
        private float biteTimer, lunge;
        private float speed, age, phase, startX, stateTime, flash;

        public BugData Data { get; private set; }
        public double Health { get; private set; }
        public double MaxHealth { get; private set; }
        public double RewardMultiplier { get; private set; }
        public bool IsAlive => isActiveAndEnabled && state == State.Alive;
        /// <summary>The lowest point of the bug's picture, in world units.</summary>
        public float BottomY => body.bounds.min.y;
        public float TapRadius => BaseTapRadius * Mathf.Max(0.8f, Data.visualScale);
        /// <summary>Rough radius of the picture beyond that of a normal bug. 0 for small bugs.</summary>
        public float BodyRadius => Mathf.Max(0, Data.visualScale - 1) * 0.6f;
        /// <summary>Unique among all bugs, and new on every reuse, so holders of an old reference can tell the bug was recycled.</summary>
        public int SpawnId { get; private set; }

        /// <summary>True when attacks already on their way will finish the bug.</summary>
        public bool IsDoomed => reservedDamage >= Health;

        public void Spawn(BugSpawner owner, BugData data, Vector3 position, Rect playArea, double health, float moveSpeed, double rewardMultiplier)
        {
            spawner = owner;
            Data = data;
            SpawnId = ++lastSpawnId;
            Health = MaxHealth = health;
            RewardMultiplier = rewardMultiplier;
            speed = moveSpeed;
            area = playArea;
            state = State.Alive;
            holder = null;
            hunting = false;
            prey = null;
            lunge = 0;
            reservedDamage = 0;
            gilded = false;
            frozenLeft = heldLeft = 0;
            ice.enabled = goldGlow.enabled = false;
            age = stateTime = flash = 0;
            phase = UnityEngine.Random.value * 10f;
            startX = position.x;

            transform.position = position;
            visual.localScale = Vector3.one * data.visualScale;
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            body.sprite = data.bugSprite;
            float seat = data.bugSprite != null ? data.bugSprite.bounds.extents.y * data.visualScale * 0.7f : 0.3f;
            perch = data.visualScale > 1.5f ? Vector3.up * seat
                : new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), seat + UnityEngine.Random.Range(0, 0.55f), 0);
            body.color = data.tint;
            // Large bugs go behind small ones so they never hide them.
            body.sortingOrder = data.visualScale > 1.5f ? 19 : 20;
            swarm = null;
            bubble.Hide();
            healthBar.gameObject.SetActive(false);
            healthBar.transform.localPosition = new Vector3(0, 0.6f * data.visualScale, 0);
        }

        /// <summary>Protects the bug with what the swarm has learned so far.</summary>
        public void GrowBubble(SwarmManager owner)
        {
            swarm = owner;
            resisted = owner.Resisted;
            weakness = owner.Weakness;
            bubble.Show(owner.GetColor(weakness), owner.GetIcon(weakness), Data.visualScale);
        }

        /// <summary>Turns the bug to gold: whoever kills it earns three times the coins.</summary>
        public void Gild() => gilded = true;

        /// <summary>Stops the bug for a while. Bosses only slow down. Frozen bugs take extra damage.</summary>
        public void Freeze(float seconds) => frozenLeft = Mathf.Max(frozenLeft, seconds);

        /// <summary>Stops any bug completely, bosses included.</summary>
        public void Hold(float seconds) => heldLeft = Mathf.Max(heldLeft, seconds);

        /// <summary>Pushes the bug back up. Bosses are too heavy.</summary>
        public void Knock(float distance)
        {
            if (!IsAlive || Data.visualScale > 1.5f) return;
            Vector3 position = transform.position;
            position.y = Mathf.Min(area.yMax, position.y + distance);
            transform.position = position;
        }

        private Color BaseColor => gilded ? GildedColor : Data.tint;

        private void UpdateStatus()
        {
            bool alive = state == State.Alive;
            ice.enabled = alive && frozenLeft > 0;
            goldGlow.enabled = alive && gilded;
            if (ice.enabled) ice.transform.localScale = Vector3.one * Data.visualScale;
            if (goldGlow.enabled) goldGlow.transform.localScale = Vector3.one * (Data.visualScale * (1 + 0.12f * Mathf.Sin(age * 7)));
        }

        /// <summary>False for tongues and shurikens on a bug that only the player can fight.</summary>
        public bool CanBeHurtBy(AttackMethod method) => method != AttackMethod.Tongue || !Data.ignoredByFrogs;

        private float GetDamageFactor(AttackMethod method) =>
            GetArmorFactor(Data) * (swarm != null ? swarm.GetDamageFactor(method, resisted, weakness) : 1);

        /// <summary>Keeps the bug at the same relative height when the visible pond changes size.</summary>
        public void SetArea(Rect newArea)
        {
            if (state == State.Alive && newArea != area)
            {
                Vector3 position = transform.position;
                position.y = newArea.yMin + (position.y - area.yMin) / area.height * newArea.height;
                transform.position = position;
            }
            area = newArea;
        }

        // Only tongues travel, so only they reserve damage.
        public void ReserveDamage(double amount) => reservedDamage += amount * GetDamageFactor(AttackMethod.Tongue);
        public void ReleaseDamage(double amount) => reservedDamage = Math.Max(0, reservedDamage - amount * GetDamageFactor(AttackMethod.Tongue));

        /// <summary>
        /// Returns true when this hit killed the bug. A direct hit by the player also counts as a number of taps:
        /// it takes at least that share of the bug's Maximum Taps, so a bug keeps its number of taps in every stage.
        /// </summary>
        public bool TakeDamage(double amount, FrogController source, AttackMethod method, double rewardBoost = 1, double taps = 0)
        {
            if (!IsAlive || amount <= 0 || !CanBeHurtBy(method)) return false;
            amount *= GetDamageFactor(method) * (frozenLeft > 0 ? FrozenDamage : 1);
            amount = Math.Max(amount, taps * MaxHealth / Data.maximumTaps);
            Health -= amount;
            // Three thirds must kill, whatever the rounding.
            if (Health < MaxHealth * 1e-6) Health = 0;
            if (gilded) rewardBoost *= Data.isGiant ? GildedGiantReward : GildedReward;
            bool weak = swarm != null && method == weakness;
            if (weak) rewardBoost *= swarm.WeakReward;
            if (weak || (swarm != null && method == resisted))
            {
                bubble.Hit();
                spawner.HandleBubbleHit(this, weak);
            }
            flash = 1;
            if (Health > 0)
            {
                healthBar.gameObject.SetActive(true);
                healthBar.SetFill((float)(Health / MaxHealth));
                spawner.HandleHurt(this, amount, method);
                return false;
            }

            healthBar.gameObject.SetActive(false);
            bubble.Hide();
            state = State.Dying;
            stateTime = 0;
            spawner.HandleKilled(this, source, method, rewardBoost, weak);
            return true;
        }

        /// <summary>Sticks a killed bug to the tongue until FinishCatch.</summary>
        public void AttachTo(Transform tongueTip)
        {
            state = State.Caught;
            holder = tongueTip;
        }

        public void FinishCatch()
        {
            if (state != State.Caught) return;
            holder = null;
            spawner.Recycle(this);
        }

        /// <summary>Share of damage that gets through the bug's armor.</summary>
        public static float GetArmorFactor(BugData data)
        {
            float factor = 1;
            foreach (BugAbility ability in data.abilities)
                if (ability.type == BugAbilityType.Armor) factor *= 1 - Mathf.Clamp(ability.value, 0, 0.95f);
            return factor;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            UpdateStatus();
            AnimateFrames();
            switch (state)
            {
                case State.Alive: UpdateAlive(dt); break;
                case State.Caught: UpdateCaught(dt); break;
                case State.Dying: UpdateDying(dt); break;
            }
        }

        private void UpdateAlive(float dt)
        {
            frozenLeft -= dt;
            heldLeft -= dt;
            bool held = heldLeft > 0, frozen = frozenLeft > 0 || held;
            float speedNow = held ? 0 : !frozen ? speed : Data.visualScale > 1.5f ? speed * 0.65f : 0;
            float x = startX + Mathf.Sin(age * 1.7f + phase) * 0.18f;
            foreach (BugAbility ability in Data.abilities)
            {
                switch (ability.type)
                {
                    case BugAbilityType.ZigZag:
                        x += Mathf.Sin((age + phase) * ability.rate * Mathf.PI * 2) * ability.value;
                        break;
                    case BugAbilityType.Dash:
                        if (Mathf.Repeat(age * ability.rate + phase, 1) < 0.3f) speedNow *= ability.value;
                        break;
                    case BugAbilityType.Regenerate:
                        if (Health < MaxHealth)
                        {
                            Health = Math.Min(MaxHealth, Health + MaxHealth * ability.value * dt);
                            healthBar.SetFill((float)(Health / MaxHealth));
                        }
                        break;
                }
            }

            Vector3 position = transform.position;
            float previousX = position.x;
            hunting |= position.y < area.yMin + HuntHeight;
            if (hunting)
            {
                if (speedNow > 0) Hunt(ref position, speedNow * dt, dt);
            }
            else
            {
                if (!frozen) position.x = Mathf.Clamp(x, area.xMin + 0.4f, area.xMax - 0.4f);
                position.y -= speedNow * spawner.VerticalScale * dt;
            }
            transform.position = position;

            float lean = dt > 0 ? Mathf.Clamp((position.x - previousX) / dt * 12f, -25, 25) : 0;
            visual.localRotation = Quaternion.Lerp(visual.localRotation, Quaternion.Euler(0, 0, lean), dt * 8);
            float wobble = Mathf.Sin(age * 9f + phase) * 0.04f;
            flash = Mathf.MoveTowards(flash, 0, dt * 6);
            visual.localScale = new Vector3(1 + wobble, 1 - wobble, 1) * (Data.visualScale * (1 + flash * 0.25f));
            body.color = Color.Lerp(BaseColor, new Color(1f, 0.55f, 0.55f), flash);
            lunge = Mathf.MoveTowards(lunge, 0, dt * 5);
            visual.localPosition = Vector3.down * (Mathf.Sin(lunge * Mathf.PI) * 0.25f);
        }

        /// <summary>True while the bug sits on this frog's head.</summary>
        public bool IsBiting(IPrey frog) => IsAlive && hunting && prey == frog
            && (transform.position - frog.HeadPosition - perch).sqrMagnitude < 0.05f;

        /// <summary>Flies to the nearest frog, sits on its head and bites until one of them is dead.</summary>
        private void Hunt(ref Vector3 position, float step, float dt)
        {
            if (prey == null || !prey.CanBeBitten) prey = spawner.FindPrey(position);
            if (prey == null) return;

            Vector3 seat = prey.HeadPosition + perch;
            position = Vector3.MoveTowards(position, seat, step);
            if ((position - seat).sqrMagnitude > 0.02f)
            {
                biteTimer = FirstBiteDelay;
                return;
            }
            biteTimer -= dt;
            if (biteTimer > 0) return;
            biteTimer = Data.biteInterval;
            lunge = 1;
            prey.TakeBite(spawner.GetBiteDamage(Data), Data);
        }

        private void UpdateCaught(float dt)
        {
            if (holder != null) transform.position = holder.position;
            visual.Rotate(0, 0, 540 * dt);
            float size = Data.visualScale;
            visual.localScale = Vector3.MoveTowards(visual.localScale, Vector3.one * (0.5f * size), dt * 3 * size);
        }

        private void UpdateDying(float dt)
        {
            stateTime += dt;
            float t = Mathf.Clamp01(stateTime / DeathDuration);
            float squash = Mathf.Sin(t * Mathf.PI) * 0.45f;
            visual.localScale = new Vector3(1 + squash, 1 - squash, 1) * (Data.visualScale * (1 - t * t));
            Color color = Data.tint;
            color.a *= 1 - t;
            body.color = color;
            if (t >= 1) spawner.Recycle(this);
        }

        private void AnimateFrames()
        {
            Sprite[] frames = Data.animationFrames;
            if (frames == null || frames.Length == 0) return;
            Sprite frame = frames[(int)(age * Data.animationFramesPerSecond) % frames.Length];
            if (frame != null) body.sprite = frame;
        }
    }
}
