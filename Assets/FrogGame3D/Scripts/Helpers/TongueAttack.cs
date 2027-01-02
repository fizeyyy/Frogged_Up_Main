using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// COMMON FROG. The tongue shoots at a bug and bends on to further bugs nearby. Every bug on the way is hit
    /// at the moment the tip reaches it.
    /// </summary>
    public class TongueAttack : HelperAttack
    {
        [SerializeField] private Transform tip;
        [Tooltip("A cylinder of length 1 along y. Copied for every bend.")]
        [SerializeField] private Transform segment;
        [SerializeField, Min(0.01f)] private float thickness = 0.09f;
        [SerializeField, Min(1)] private float speed = 26f;
        [Header("Chain")]
        [Tooltip("Further bugs the tongue jumps to.")]
        [SerializeField, Min(0)] private int chains = 2;
        [SerializeField, Min(0)] private float chainRange = 3.2f;
        [Tooltip("Damage on further bugs compared with the first.")]
        [SerializeField, Min(0)] private float chainDamage = 0.7f;

        private static readonly Vector3 BodyHeight = Vector3.up * 0.55f;

        private readonly List<Transform> segments = new List<Transform>();
        private readonly List<Vector3> bends = new List<Vector3>();
        private readonly List<int> hits = new List<int>();
        private readonly List<Enemy> found = new List<Enemy>();
        private EnemyReference target;
        private Vector3 aim, tipPosition;
        private bool active, returning;
        private int maximumChains;

        public override bool IsBusy => active;

        /// <summary>From cards. The golden tongue does not chain.</summary>
        protected virtual int ExtraChains => Mathf.RoundToInt(Services.Stats.Bonus(RunStat.Chains));

        /// <summary>From cards for the Common Frog.</summary>
        protected virtual float DamageFactor => Services.Stats.Factor(RunStat.TongueDamage);

        public override void Initialize(HelperFrog frog, CombatServices services)
        {
            base.Initialize(frog, services);
            if (segments.Count == 0) segments.Add(segment);
            Hide();
        }

        public override void Begin(Enemy enemy)
        {
            active = true;
            maximumChains = chains + ExtraChains;
            while (segments.Count < maximumChains + 1) segments.Add(Instantiate(segment, segment.parent));
            returning = false;
            bends.Clear();
            hits.Clear();
            target = new EnemyReference(enemy);
            aim = enemy.Position + BodyHeight;
            tipPosition = Frog.MouthPosition;
            tip.gameObject.SetActive(true);
            Services.Feedback.PlayTongue();
        }

        public override void Tick(float deltaTime)
        {
            if (!active) return;
            float left = speed * deltaTime * (returning ? 1.5f : 1);
            // One frame can reach several bends.
            while (left > 0 && active)
            {
                if (!returning && target.Current != null) aim = target.Current.Position + BodyHeight;
                Vector3 goal = !returning ? aim : bends.Count > 0 ? bends[bends.Count - 1] : Frog.MouthPosition;
                float distance = Vector3.Distance(tipPosition, goal);
                tipPosition = Vector3.MoveTowards(tipPosition, goal, left);
                left -= distance;
                if (left < 0) break;
                if (!returning) Reach();
                else if (bends.Count > 0) bends.RemoveAt(bends.Count - 1);
                else active = false;
            }
            if (active) Draw();
            else Hide();
        }

        private void Reach()
        {
            Enemy enemy = target.Current;
            if (enemy != null)
            {
                hits.Add(enemy.SpawnId);
                Vector3 position = enemy.Position;
                BeforeHit(enemy);
                Services.Enemies.Damage(enemy, new DamageInfo
                {
                    kind = AttackKind.Tongue, amount = Frog.Damage * DamageFactor * (hits.Count > 1 ? chainDamage : 1),
                    direction = position - Frog.transform.position, knockback = 2 * Services.Stats.Factor(RunStat.Knockback)
                });
                Enemy next = hits.Count <= maximumChains ? FindNext(position) : null;
                if (next != null)
                {
                    bends.Add(tipPosition);
                    target = new EnemyReference(next);
                    return;
                }
            }
            returning = true;
        }

        /// <summary>Effects that the hit itself should profit from.</summary>
        protected virtual void BeforeHit(Enemy enemy) { }

        private Enemy FindNext(Vector3 from)
        {
            Services.Enemies.Find(from, chainRange, found);
            Enemy best = null;
            float nearest = float.MaxValue;
            foreach (Enemy enemy in found)
            {
                float distance = (enemy.Position - from).sqrMagnitude;
                if (distance >= nearest || hits.Contains(enemy.SpawnId)) continue;
                nearest = distance;
                best = enemy;
            }
            return best;
        }

        private void Draw()
        {
            Vector3 from = Frog.MouthPosition;
            for (int i = 0; i < segments.Count; i++)
            {
                bool used = i <= bends.Count;
                if (segments[i].gameObject.activeSelf != used) segments[i].gameObject.SetActive(used);
                if (!used) continue;
                Vector3 to = i < bends.Count ? bends[i] : tipPosition;
                Vector3 offset = to - from;
                segments[i].SetPositionAndRotation(from, offset.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, offset) : Quaternion.identity);
                SetWorldScale(segments[i], new Vector3(thickness, offset.magnitude, thickness));
                from = to;
            }
            tip.position = tipPosition;
        }

        /// <summary>The frog is scaled itself, which must not change the length of its tongue.</summary>
        private static void SetWorldScale(Transform item, Vector3 scale)
        {
            float parent = item.parent.lossyScale.x;
            item.localScale = scale / Mathf.Max(0.001f, parent);
        }

        private void Hide()
        {
            tip.gameObject.SetActive(false);
            foreach (Transform item in segments) item.gameObject.SetActive(false);
        }
    }
}
