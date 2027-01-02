using System.Collections.Generic;
using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>One helper frog: hops after its place beside the hero, picks targets and attacks by itself. Cannot be hurt.</summary>
    public class HelperFrog : MonoBehaviour
    {
        private const float CrowdRadius = 2.2f;
        private const int CrowdSamples = 8;
        private const float CrashSeconds = 0.55f, CrashHeight = 4f;
        private const float LeaveSeconds = 0.5f, EndingSeconds = 6f;

        [SerializeField] private HelperAttack attack;
        [SerializeField] private Transform visual;
        [Tooltip("The open mouth, shown while attacking. Attacks start here.")]
        [SerializeField] private Transform mouth;

        [Header("Hopping")]
        [SerializeField, Min(0.05f)] private float hopSeconds = 0.27f;
        [Tooltip("Longest jump. Together with the time above, this is the frog's speed.")]
        [SerializeField, Min(0.1f)] private float hopLength = 2.3f;
        [SerializeField, Min(0)] private float hopHeight = 0.55f;
        [Tooltip("The frog stays put while its place is closer than this.")]
        [SerializeField, Min(0)] private float restDistance = 0.45f;
        [Tooltip("Further away than this, the frog jumps straight back to the hero.")]
        [SerializeField, Min(1)] private float lostDistance = 14f;

        private readonly List<Enemy> found = new List<Enemy>();
        private readonly List<Enemy> crowd = new List<Enemy>();
        private CombatServices services;
        private Arena arena;
        private Vector3 hopFrom, hopTo;
        private float hopAge = -1, hopWait, cooldown, age, recoil, mouthOpen, lookLeft, spawnAge;
        private Quaternion look;
        private bool crashing;
        private float crashAge;
        private Vector3 crashTarget;
        private System.Action<Vector3> crashLanded;
        private const float GrowthPerLevel = 0.12f;
        private float stay, stayLeft, leaveAge, levelDamage = 1;
        private Vector3 normalScale;
        /// <summary>Null when the frog stays until the end.</summary>
        private FrogTimer timer;

        public HelperFrogData Data { get; private set; }
        public float Damage => Data.damage * levelDamage * services.Stats.Factor(RunStat.FrogDamage);
        public Vector3 MouthPosition => mouth.position;

        public void Initialize(HelperFrogData data, CombatServices combat, Arena pond, Vector3 position)
        {
            Data = data;
            services = combat;
            arena = pond;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, 180, 0));
            look = transform.rotation;
            cooldown = Random.Range(0.3f, 0.3f + data.attackInterval * 0.5f);
            age = Random.value * 10;
            attack.Initialize(this, combat);
            Animate(0);
        }

        /// <summary>The time it stays is over, and it has finished its attack.</summary>
        public bool IsTimeOver => timer != null && stayLeft <= 0 && !crashing && !attack.IsBusy;

        /// <summary>Lets the frog leave after a while.</summary>
        public void LimitStay(float seconds, FrogTimer ring)
        {
            stay = stayLeft = seconds;
            timer = ring;
            timer.Show(transform.position, 1, false);
        }

        /// <summary>Makes it stronger and a little larger.</summary>
        /// <param name="extraStay">Seconds added to the time it has left. Changes nothing for a frog that stays until the end.</param>
        public void SetLevel(int level, float damageFactor, float extraStay)
        {
            if (normalScale == Vector3.zero) normalScale = transform.localScale;
            transform.localScale = normalScale * (1 + GrowthPerLevel * (level - 1));
            levelDamage = damageFactor;
            if (timer == null) return;
            stay += extraStay;
            stayLeft += extraStay;
        }

        /// <summary>Jumps out of the picture. Returns true when it is gone.</summary>
        public bool TickLeaving(float deltaTime)
        {
            if (timer != null) Destroy(timer.gameObject);
            timer = null;
            leaveAge += deltaTime;
            Animate(deltaTime);
            return leaveAge >= LeaveSeconds;
        }

        /// <summary>Leaps onto a place in a high arc. Afterwards it hops back by itself.</summary>
        /// <param name="landed">Told where the frog came down.</param>
        public void Crash(Vector3 target, float delay, System.Action<Vector3> landed)
        {
            crashTarget = arena.Clamp(target, 0.5f);
            crashAge = -delay;
            crashing = true;
            crashLanded = landed;
        }

        private void TickCrash(float deltaTime)
        {
            if (crashAge < 0) hopFrom = transform.position;
            crashAge += deltaTime;
            float t = Mathf.Clamp01(crashAge / CrashSeconds);
            transform.position = Vector3.Lerp(hopFrom, crashTarget, t);
            Vector3 direction = crashTarget - hopFrom;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.01f) transform.rotation = look = Quaternion.LookRotation(direction);
            if (t < 1) return;
            crashing = false;
            hopAge = -1;
            hopWait = 0.15f;
            recoil = 1;
            crashLanded(crashTarget);
        }

        /// <param name="place">Where this frog belongs right now.</param>
        /// <param name="attackSpeed">1 = normal, 0 = starts no new attacks.</param>
        public void Tick(Vector3 place, float deltaTime, float attackSpeed)
        {
            spawnAge += deltaTime;
            if (timer != null)
            {
                stayLeft -= deltaTime;
                timer.Show(transform.position, stayLeft / stay, stayLeft < EndingSeconds);
                if (stayLeft <= 0) attackSpeed = 0;
            }
            if (crashing)
            {
                TickCrash(deltaTime);
                attack.Tick(deltaTime);
                Animate(deltaTime);
                return;
            }
            Move(place, deltaTime);
            attack.Tick(deltaTime);
            cooldown -= deltaTime * attackSpeed;
            // Lands before its first attack.
            if (attackSpeed > 0 && cooldown <= 0 && spawnAge > 0.5f && !attack.IsBusy) TryAttack();
            Animate(deltaTime);
        }

        private void TryAttack()
        {
            Enemy target = ChooseTarget();
            if (target == null)
            {
                // Searching is the expensive part, so not every frame.
                cooldown = 0.12f;
                return;
            }
            cooldown = Data.attackInterval / (services.Stats.Factor(RunStat.FrogAttackSpeed) * attack.SpeedFactor);
            Vector3 direction = target.Position - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.001f) look = Quaternion.LookRotation(direction);
            transform.rotation = look;
            lookLeft = 0.35f;
            recoil = 1;
            mouthOpen = 1;
            attack.Begin(target);
        }

        private Enemy ChooseTarget()
        {
            EnemySystem enemies = services.Enemies;
            if (Data.targeting == TargetRule.Nearest) return enemies.FindNearest(transform.position, Data.range);

            enemies.Find(transform.position, Data.range, found);
            if (found.Count == 0) return null;
            if (Data.targeting == TargetRule.NotGolden)
            {
                Enemy nearest = null;
                float shortest = float.MaxValue;
                foreach (Enemy enemy in found)
                {
                    // Gold bugs stay possible targets, but only when nothing else is left.
                    float distance = (enemy.Position - transform.position).sqrMagnitude + (enemy.IsGolden ? 10000 : 0);
                    if (distance >= shortest) continue;
                    shortest = distance;
                    nearest = enemy;
                }
                return nearest;
            }

            // A few samples find a good crowd without counting around every bug.
            Enemy best = null;
            int most = -1;
            int samples = Mathf.Min(CrowdSamples, found.Count), offset = Random.Range(0, found.Count);
            for (int i = 0; i < samples; i++)
            {
                Enemy enemy = found[(offset + i * found.Count / samples) % found.Count];
                enemies.Find(enemy.Position, CrowdRadius, crowd);
                int count = 0;
                foreach (Enemy other in crowd)
                    if (Data.targeting != TargetRule.NotFrozen || !other.IsFrozen) count++;
                if (count <= most) continue;
                most = count;
                best = enemy;
            }
            return best;
        }

        private void Move(Vector3 place, float deltaTime)
        {
            Vector3 position = transform.position;
            if (hopAge < 0)
            {
                hopWait -= deltaTime;
                Vector3 offset = place - position;
                offset.y = 0;
                float distance = offset.magnitude;
                if (distance > restDistance && hopWait <= 0)
                {
                    hopFrom = position;
                    hopTo = arena.Clamp(position + Vector3.ClampMagnitude(offset, distance > lostDistance ? distance : hopLength), 0.4f);
                    hopAge = 0;
                    if (lookLeft <= 0) look = Quaternion.LookRotation(offset);
                }
            }
            if (hopAge >= 0)
            {
                hopAge += deltaTime;
                float t = Mathf.Clamp01(hopAge / hopSeconds);
                transform.position = Vector3.Lerp(hopFrom, hopTo, t);
                if (t >= 1)
                {
                    hopAge = -1;
                    // Not all in step, but never slow enough to fall behind.
                    hopWait = Random.Range(0, 0.04f);
                    recoil = Mathf.Max(recoil, 0.5f);
                }
            }
            lookLeft -= deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 900 * deltaTime);
        }

        private void Animate(float deltaTime)
        {
            age += deltaTime;
            recoil = Mathf.MoveTowards(recoil, 0, deltaTime * 5);
            mouthOpen = attack.IsBusy ? 1 : Mathf.MoveTowards(mouthOpen, 0, deltaTime * 4);
            float air = hopAge >= 0 ? Mathf.Sin(Mathf.Clamp01(hopAge / hopSeconds) * Mathf.PI) : 0;
            // New frogs fall from the sky.
            float drop = Mathf.Clamp01(spawnAge / 0.4f);
            float leap = crashing ? Mathf.Sin(Mathf.Clamp01(crashAge / CrashSeconds) * Mathf.PI) : 0;
            float height = air * hopHeight + leap * CrashHeight + (1 - drop * drop) * 7;
            // And they go the same way.
            float leave = Mathf.Clamp01(leaveAge / LeaveSeconds);
            height += leave * leave * 12;
            float stretch = air * 0.18f - recoil * 0.22f + Mathf.Sin(age * 2.8f) * 0.025f;
            visual.localPosition = Vector3.up * (height / transform.lossyScale.y);
            visual.localRotation = Quaternion.Euler(-air * 14 + (crashing ? Mathf.Clamp01(crashAge / CrashSeconds) * 360 : 0), 0, 0);
            visual.localScale = new Vector3(1 - stretch * 0.5f, 1 + stretch, 1 - stretch * 0.5f);
            // Never exactly 0, because the attack still needs its position.
            mouth.localScale = Vector3.one * Mathf.Max(0.01f, Easing.OutCubic(mouthOpen));
        }
    }
}
