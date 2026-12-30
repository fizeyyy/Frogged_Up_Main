using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp
{
    public enum BossAction { Charge, Slam, Summon, Stunned, Enraged, Shoot, Impact, Shriek, Web, Leap, Slice, Burrow, Dust, Burst, Fly, Sting, Dive, Roll, Quake }

    /// <summary>
    /// The boss of a run: walks after the hero and uses attacks that are announced on the ground or by a pose.
    /// It fights harder in every phase. The charge, the slam and the shots are shared; what makes a boss special are the
    /// BossMoves beside this component. Every boss has a way to get stunned, which is the moment to strike.
    /// </summary>
    public class BossBrain : EnemyBrain
    {
        private enum State { Walk, AimCharge, Charge, AimSlam, AimVolley, Barrage, Summon, Recover, Stunned, Roar, Special }

        /// <summary>How it fights below a share of its health.</summary>
        [Serializable]
        public class Phase
        {
            [Tooltip("Begins when its health falls to this share. The first phase should have 1.")]
            [Range(0, 1)] public float healthShare = 1;
            [Tooltip("Shown on screen when the phase begins. The first hint appears when the boss arrives.")]
            public string title = "", hint = "";
            [Tooltip("Multiplies walking speed.")]
            [Min(0.1f)] public float speed = 1;
            [Tooltip("Multiplies the damage of all its attacks.")]
            [Min(0)] public float damage = 1;
            [Tooltip("Seconds of walking between two attacks.")]
            [Min(0)] public float pause = 2.2f;
            [Tooltip("Charges one after another. Only the last one leaves it stunned.")]
            [Min(1)] public int chargesInRow = 1;

            [Header("Chance of each attack compared with the others. 0 = never")]
            [Min(0)] public float chargeWeight = 1;
            [Min(0)] public float slamWeight = 3;
            [Tooltip("A fan of shots along the ground.")]
            [Min(0)] public float volleyWeight;
            [Tooltip("Shots that fall from the sky around the hero.")]
            [Min(0)] public float barrageWeight;
            [Min(1)] public int volleyShots = 3;
            [Min(1)] public int barrageShots = 5;

            [Tooltip("Bugs it calls at once. 0 = never.")]
            [Min(0)] public int summonCount = 5;
            [Tooltip("Shows the enraged colours.")]
            public bool enraged;
        }

        [SerializeField] private Telegraph telegraph;
        [SerializeField] private BossRig rig;
        [Tooltip("Only for bosses with a volley or a barrage.")]
        [SerializeField] private BossShots shots;
        [Tooltip("Circles above the head while stunned.")]
        [SerializeField] private Transform stars;

        [Header("Phases, in order")]
        [SerializeField] private List<Phase> phases = new List<Phase> { new Phase() };
        [Tooltip("Seconds it stands and roars when a phase begins.")]
        [SerializeField, Min(0)] private float roarSeconds = 1.3f;

        [Header("Rhythm")]
        [Tooltip("Extra seconds before its very first attack.")]
        [SerializeField, Min(0)] private float firstPause = 2f;
        [SerializeField, Min(0)] private float recoverSeconds = 0.6f;
        [Tooltip("Attacks between two summons.")]
        [SerializeField, Min(1)] private int attacksPerSummon = 3;
        [Tooltip("Walks this much faster while the hero is out of sight.")]
        [SerializeField, Min(1)] private float catchUpFactor = 2.2f;
        [SerializeField, Min(1)] private float catchUpDistance = 12f;

        [Tooltip("Does not walk closer to the hero than this. 0 = walks right up.")]
        [SerializeField, Min(0)] private float keepDistance;

        [Header("Charge")]
        [SerializeField, Min(0.1f)] private float chargeWarning = 1f;
        [SerializeField, Min(1)] private float chargeSpeed = 17f;
        [SerializeField, Min(1)] private float chargeLength = 13f;
        [Tooltip("Runs this far past the hero, so it ends up stunned within reach.")]
        [SerializeField, Min(0)] private float chargeOvershoot = 4f;
        [Tooltip("Only starts when the hero is closer than this.")]
        [SerializeField, Min(1)] private float chargeRange = 9f;
        [SerializeField, Min(0)] private float chargeDamage = 24f;
        [SerializeField, Min(0)] private float chargePush = 16f;
        [SerializeField, Min(0)] private float stunSeconds = 2.8f;

        [Tooltip("Length of the warning for the second and later charges in a row, compared with the first.")]
        [SerializeField, Range(0.3f, 1)] private float nextWarning = 0.7f;

        [Header("Slam")]
        [SerializeField, Min(0.1f)] private float slamWarning = 1f;
        [SerializeField, Min(0.5f)] private float slamRadius = 4.4f;
        [Tooltip("Chosen when the hero is closer than this.")]
        [SerializeField, Min(0.5f)] private float slamRange = 4.6f;
        [SerializeField, Min(0)] private float slamDamage = 18f;
        [SerializeField, Min(0)] private float slamPush = 11f;

        [Header("Volley")]
        [SerializeField, Min(0.1f)] private float volleyWarning = 1f;
        [Tooltip("Also the greatest distance to the hero for a barrage.")]
        [SerializeField, Min(1)] private float volleyRange = 11f;
        [SerializeField, Min(1)] private float volleyLength = 15f;
        [SerializeField, Min(0.1f)] private float volleyWidth = 1f;
        [Tooltip("Degrees between two shots.")]
        [SerializeField, Range(1, 60)] private float volleyAngle = 18f;
        [SerializeField, Min(1)] private float volleySpeed = 24f;
        [SerializeField, Min(0)] private float volleyDamage = 14f;

        [Header("Barrage")]
        [SerializeField, Min(0.1f)] private float barrageWarning = 1.1f;
        [SerializeField, Min(0.1f)] private float barrageRadius = 1.5f;
        [Tooltip("Shots land up to this far from the hero. The first one always aims at the hero.")]
        [SerializeField, Min(0)] private float barrageSpread = 5f;
        [Tooltip("Seconds between two impacts.")]
        [SerializeField, Min(0)] private float barrageDelay = 0.16f;
        [SerializeField, Min(0)] private float barrageDamage = 14f;

        [Header("Summon")]
        [SerializeField] private EnemyData summoned;
        [SerializeField, Min(0.1f)] private float summonSeconds = 0.9f;

        [Header("Defence")]
        [Tooltip("Share of the damage from helper frogs that gets through while it is not stunned.")]
        [SerializeField, Range(0, 1)] private float helperDamage = 0.5f;
        [Tooltip("Share of any damage that gets through from the front while it is not stunned. 1 = no armour.")]
        [SerializeField, Range(0, 1)] private float frontDamage = 1f;
        [Tooltip("Degrees to each side that count as the front.")]
        [SerializeField, Range(0, 180)] private float frontAngle = 80f;
        [Tooltip("Needs a rest after this many attacks and is stunned meanwhile. 0 = never.")]
        [SerializeField, Min(0)] private int attacksUntilTired;
        [Tooltip("How likely an attack is right after itself, compared to its normal weight.")]
        [SerializeField, Range(0, 1)] private float repeatFactor = 0.3f;

        private Enemy self;
        private EnemyWorld world;
        private State state;
        private float age;
        private int attacksLeft, chargesLeft, phaseIndex;
        private Vector3 direction, chargeStart;
        private float chargeDistance, plannedLength;
        private bool isWalking;
        private BossMove[] moves;
        private BossMove special;
        private BossMove lastMove;
        private State lastAttack;
        private int attacksDone;

        /// <summary>Arguments: what, where, and how large. One listener, because bosses are reused.</summary>
        public Action<BossAction, Vector3, float, Quaternion> Acted { private get; set; }
        public Action<Phase> PhaseChanged { private get; set; }
        public IReadOnlyList<Phase> Phases => phases;
        public Phase Current => phases[phaseIndex];

        /// <summary>Fights like in a later phase from the start. The last phase stays a surprise.</summary>
        public void SkipPhases(int count) => phaseIndex = Mathf.Clamp(count, 0, Mathf.Max(0, phases.Count - 2));
        private float ChargeWarning => chargeWarning * (chargesLeft < Current.chargesInRow ? nextWarning : 1);
        public bool IsStunned => state == State.Stunned;

        internal Enemy Self => self;
        internal EnemyWorld World => world;
        internal Telegraph MarkTemplate => telegraph;

        public override float GetDamageFactor(AttackKind kind, Vector3 direction)
        {
            if (kind == AttackKind.Divine || IsStunned) return 1;
            float factor = kind == AttackKind.Sword ? 1 : helperDamage;
            if (state == State.Special) factor *= special.GetDamageFactor(kind);
            return IsBlocked(kind, direction) ? factor * frontDamage : factor;
        }

        /// <param name="direction">Where the hit goes.</param>
        public override bool IsBlocked(AttackKind kind, Vector3 direction)
        {
            if (frontDamage >= 1 || kind == AttackKind.Divine || IsStunned) return false;
            direction.y = 0;
            return Vector3.Angle(-direction, self.transform.forward) <= frontAngle;
        }

        public override void Begin(Enemy enemy, EnemyWorld enemyWorld)
        {
            self = enemy;
            world = enemyWorld;
            attacksLeft = attacksPerSummon;
            direction = self.transform.forward;
            phaseIndex = 0;
            attacksDone = 0;
            lastMove = null;
            lastAttack = State.Walk;
            if (moves == null)
            {
                moves = GetComponents<BossMove>();
                foreach (BossMove move in moves) move.Initialize(this);
            }
            rig.SetEnraged(false);
            if (shots != null)
            {
                shots.Hit = (damage, push) => Hit(damage, push);
                shots.Landed = (place, radius) => Report(BossAction.Impact, place, radius);
            }
            End();
            Enter(State.Walk);
            age = -firstPause;
        }

        public override void End()
        {
            telegraph.Hide();
            stars.gameObject.SetActive(false);
            if (shots != null) shots.Clear();
            if (moves != null)
                foreach (BossMove move in moves) move.Clear();
        }

        public override void Tick(float deltaTime)
        {
            age += deltaTime;
            Vector3 toHero = world.Player.Position - self.Position;
            toHero.y = 0;
            self.Lift = self.Tilt = self.Shift = 0;
            isWalking = false;
            // Never cuts an attack or a stun short.
            if (state is State.Walk or State.Recover) CheckPhase();
            switch (state)
            {
                case State.Walk: Walk(toHero, deltaTime); break;
                case State.AimCharge: AimCharge(toHero, deltaTime); break;
                case State.Charge: Charge(toHero, deltaTime); break;
                case State.AimSlam: AimSlam(toHero, deltaTime); break;
                case State.AimVolley: AimVolley(toHero, deltaTime); break;
                case State.Barrage: Barrage(toHero, deltaTime); break;
                case State.Summon: Summon(); break;
                case State.Roar:
                    self.Tilt = -18 + Mathf.Sin(age * 50) * 4;
                    if (age >= roarSeconds) Enter(State.Walk);
                    break;
                case State.Recover:
                    if (age < recoverSeconds) break;
                    if (attacksUntilTired > 0 && attacksDone >= attacksUntilTired) Rest();
                    else Enter(State.Walk);
                    break;
                case State.Special:
                    switch (special.Tick(deltaTime))
                    {
                        case MoveResult.Done: Enter(State.Recover); break;
                        case MoveResult.Tired: Rest(); break;
                    }
                    break;
                case State.Stunned:
                    self.Tilt = 14 + Mathf.Sin(age * 5) * 5;
                    stars.Rotate(0, 220 * deltaTime, 0, Space.World);
                    if (age >= stunSeconds) Enter(State.Walk);
                    break;
            }
            foreach (BossMove move in moves) move.TickLeftovers(deltaTime);
            if (state != State.Charge && !(state == State.Special && special.IsAway)) KeepHeroOutside();
            if (shots != null) shots.Tick(world.Player.Position, world.Player.BodyRadius, deltaTime);
            rig.Tick(isWalking, state is State.AimCharge or State.AimSlam or State.AimVolley or State.Barrage or State.Summon or State.Roar or State.Special, deltaTime);
        }

        /// <summary>Stands there helplessly for a while.</summary>
        private void Rest()
        {
            attacksDone = 0;
            Report(BossAction.Stunned, self.Position, self.Data.bodyRadius);
            Enter(State.Stunned);
        }

        private void Enter(State next)
        {
            state = next;
            age = 0;
            if (stars.gameObject.activeSelf != IsStunned) stars.gameObject.SetActive(IsStunned);
        }

        /// <summary>One strong hit can skip a phase.</summary>
        private void CheckPhase()
        {
            int next = phaseIndex;
            while (next + 1 < phases.Count && self.Health <= self.MaximumHealth * phases[next + 1].healthShare) next++;
            if (next == phaseIndex) return;
            phaseIndex = next;
            // Calls bugs as its first act, when this phase can.
            attacksLeft = 0;
            rig.SetEnraged(Current.enraged);
            Report(BossAction.Enraged, self.Position, self.Data.bodyRadius * 3);
            PhaseChanged?.Invoke(Current);
            Enter(State.Roar);
        }

        private void Walk(Vector3 toHero, float deltaTime)
        {
            Turn(toHero, deltaTime);
            float distance = toHero.magnitude, touching = self.Data.bodyRadius + world.Player.BodyRadius;
            float speed = self.Speed * Current.speed * (distance > catchUpDistance ? catchUpFactor : 1) * (self.IsChilled ? 0.6f : 1);
            float room = distance - Mathf.Max(touching, keepDistance);
            isWalking = room > 0.05f;
            if (isWalking) MoveTo(self.Position + toHero / distance * Mathf.Min(speed * deltaTime, room));
            if (self.TickAttack(world.Health.IsAlive && distance <= touching + self.Data.attackReach, deltaTime)) Hit(self.Data.attackDamage, Vector3.zero);

            if (age < Current.pause || !world.Health.IsAlive) return;
            if (attacksLeft <= 0 && summoned != null && Current.summonCount > 0)
            {
                attacksLeft = attacksPerSummon;
                Enter(State.Summon);
            }
            else StartAttack(distance);
        }

        /// <summary>An attack comes less often right after itself.</summary>
        private float GetWeight(BossMove move, float distance) => move.GetWeight(phaseIndex, distance) * (move == lastMove ? repeatFactor : 1);

        private float GetWeight(float weight, State attack) => weight * (lastMove == null && attack == lastAttack ? repeatFactor : 1);

        /// <summary>Picks one of the attacks that can reach the hero. Without any it keeps walking.</summary>
        private void StartAttack(float distance)
        {
            bool canShoot = shots != null && distance <= volleyRange;
            float charge = distance <= chargeRange ? GetWeight(Current.chargeWeight, State.AimCharge) : 0, slam = distance <= slamRange ? GetWeight(Current.slamWeight, State.AimSlam) : 0,
                volley = canShoot ? GetWeight(Current.volleyWeight, State.AimVolley) : 0, barrage = canShoot ? GetWeight(Current.barrageWeight, State.Barrage) : 0;
            float shared = charge + slam + volley + barrage, total = shared;
            foreach (BossMove move in moves) total += GetWeight(move, distance);
            if (total <= 0) return;
            attacksLeft--;
            attacksDone++;
            float roll = Random.value * total;
            if (roll >= shared)
            {
                roll -= shared;
                foreach (BossMove move in moves)
                {
                    float weight = GetWeight(move, distance);
                    if (weight <= 0) continue;
                    special = move;
                    roll -= weight;
                    if (roll < 0) break;
                }
                special.Begin(phaseIndex);
                lastMove = special;
                Enter(State.Special);
                return;
            }
            lastMove = null;
            if (roll < slam) Enter(State.AimSlam);
            else if (roll < slam + volley) Enter(State.AimVolley);
            else if (roll < slam + volley + barrage)
            {
                shots.Drop(world.Player.Position, Current.barrageShots, barrageRadius, barrageSpread, barrageWarning, barrageDelay, barrageDamage, world.Arena);
                Report(BossAction.Shoot, self.Position, self.Data.bodyRadius);
                Enter(State.Barrage);
            }
            else
            {
                chargesLeft = Current.chargesInRow;
                Enter(State.AimCharge);
            }
            lastAttack = state;
        }

        private void AimVolley(Vector3 toHero, float deltaTime)
        {
            float progress = age / volleyWarning;
            // Stops aiming early, like the charge.
            if (progress < 0.6f) Turn(toHero, deltaTime, 3);
            direction = self.transform.forward;
            shots.Aim(self.Position, direction, Current.volleyShots, volleyAngle, volleyLength, volleyWidth, progress);
            if (progress < 1) return;
            shots.Fire(self.Position, direction, Current.volleyShots, volleyAngle, volleyLength, volleyWidth, volleySpeed, volleyDamage);
            Report(BossAction.Shoot, self.Position, self.Data.bodyRadius);
            Enter(State.Recover);
        }

        /// <summary>The shots fall on their own; the boss only stands still for a moment.</summary>
        private void Barrage(Vector3 toHero, float deltaTime)
        {
            Turn(toHero, deltaTime);
            self.Tilt = -10;
            if (age >= barrageWarning * 0.7f) Enter(State.Recover);
        }

        private void AimCharge(Vector3 toHero, float deltaTime)
        {
            float progress = age / ChargeWarning;
            // Stops aiming before it starts, which leaves time to step aside.
            if (progress < 0.6f)
            {
                // Has to turn right around within a shorter warning when it follows up.
                Turn(toHero, deltaTime, chargesLeft < Current.chargesInRow ? 6 : 3);
                plannedLength = Mathf.Min(chargeLength, toHero.magnitude + chargeOvershoot);
            }
            self.Tilt = -12 * Mathf.Clamp01(progress * 2);
            direction = self.transform.forward;
            Vector3 end = world.Arena.Clamp(self.Position + direction * plannedLength, self.Data.bodyRadius);
            chargeDistance = Vector3.Distance(self.Position, end);
            telegraph.ShowStrip(self.Position, direction, chargeDistance + self.Data.bodyRadius, self.Data.bodyRadius * 2, progress);
            if (progress < 1) return;
            telegraph.Hide();
            chargeStart = self.Position;
            Report(BossAction.Charge, self.Position, self.Data.bodyRadius);
            Enter(State.Charge);
        }

        private void Charge(Vector3 toHero, float deltaTime)
        {
            self.Tilt = 16;
            isWalking = true;
            float left = chargeDistance - Vector3.Distance(chargeStart, self.Position), step = Mathf.Min(chargeSpeed * deltaTime, left);
            // Looks at the whole step, so a slow frame cannot jump over the hero.
            float along = Mathf.Clamp(Vector3.Dot(toHero, direction), 0, step);
            bool hit = (toHero - direction * along).magnitude <= self.Data.bodyRadius + world.Player.BodyRadius * 0.6f;
            MoveTo(self.Position + direction * (hit ? along : step));
            if (hit && world.Health.IsAlive)
            {
                Hit(chargeDamage, direction * chargePush);
                Enter(State.Recover);
            }
            else if (left - step <= 0.05f)
            {
                chargesLeft--;
                if (chargesLeft > 0 && world.Health.IsAlive)
                {
                    Enter(State.AimCharge);
                    return;
                }
                Rest();
            }
        }

        private void AimSlam(Vector3 toHero, float deltaTime)
        {
            float progress = age / slamWarning;
            Turn(toHero, deltaTime);
            // Crouches, jumps, and is back on the ground exactly when the circle is full.
            float jump = Mathf.InverseLerp(0.45f, 1, progress);
            self.Lift = progress < 0.45f ? -0.25f * progress / 0.45f : Mathf.Sin(jump * Mathf.PI) * 2.6f;
            telegraph.ShowCircle(self.Position, slamRadius, progress);
            if (progress < 1) return;
            telegraph.Hide();
            self.Lift = 0;
            Report(BossAction.Slam, self.Position, slamRadius);
            if (toHero.magnitude <= slamRadius) Hit(slamDamage, toHero.normalized * slamPush);
            Enter(State.Recover);
        }

        private void Summon()
        {
            self.Tilt = -10 + Mathf.Sin(age * 45) * 5;
            if (age < summonSeconds) return;
            Report(BossAction.Summon, self.Position, self.Data.bodyRadius * 2);
            for (int i = 0; i < Current.summonCount; i++)
            {
                Vector3 offset = Quaternion.Euler(0, i * 360f / Current.summonCount, 0) * Vector3.forward * (self.Data.bodyRadius + 1);
                world.Enemies.Spawn(summoned, world.Arena.Clamp(self.Position + offset, summoned.bodyRadius));
            }
            Enter(State.Recover);
        }

        internal void Report(BossAction action, Vector3 place, float size) => Report(action, place, size, self.transform.rotation);
        internal void Report(BossAction action, Vector3 place, float size, Quaternion rotation) => Acted?.Invoke(action, place, size, rotation);

        internal void Hit(float damage, Vector3 push)
        {
            if (!world.Health.IsAlive) return;
            world.Player.Push(push);
            world.Health.TakeDamage(damage * Current.damage * self.DamageScale);
        }

        internal void MoveTo(Vector3 position) => self.Place(world.Arena.Clamp(position, self.Data.bodyRadius), self.transform.rotation);

        internal void Turn(Vector3 towards, float deltaTime, float factor = 1)
        {
            if (towards.sqrMagnitude < 0.001f) return;
            self.Place(self.Position, Quaternion.RotateTowards(self.transform.rotation, Quaternion.LookRotation(towards),
                self.Data.turnSpeed * factor * deltaTime));
        }

        /// <summary>Too heavy to be pushed, so the hero has to go around.</summary>
        private void KeepHeroOutside()
        {
            Vector3 offset = world.Player.Position - self.Position;
            offset.y = 0;
            float touching = self.Data.bodyRadius + world.Player.BodyRadius * 0.8f;
            if (offset.sqrMagnitude >= touching * touching || !world.Health.IsAlive) return;
            Vector3 outwards = offset.sqrMagnitude > 1e-6f ? offset.normalized : Vector3.back;
            world.Player.MoveTo(self.Position + outwards * touching);
        }
    }
}
