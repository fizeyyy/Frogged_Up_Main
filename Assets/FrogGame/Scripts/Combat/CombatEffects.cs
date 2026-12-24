using UnityEngine;

namespace FrogGame
{
    /// <summary>What a frog does besides damage. It works for its normal attack and when it is flung.</summary>
    public enum FrogPower
    {
        [Tooltip("Plain hits.")] None = 0,
        [Tooltip("The hit jumps on to nearby bugs.")] Chain = 1,
        [Tooltip("Throws piercing shurikens instead of using its tongue.")] Shuriken = 2,
        [Tooltip("Hits explode and knock bugs back up.")] Explosion = 3,
        [Tooltip("Turns bugs around the hit to gold, which multiplies their coins.")] Midas = 4,
        [Tooltip("Freezes bugs around the hit. Frozen bugs take extra damage.")] Frost = 5
    }

    /// <summary>Carries out frog powers and area attacks, and draws their short-lived pictures.</summary>
    public class CombatEffects : MonoBehaviour
    {
        [SerializeField] private FlashSprite flashPrefab;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Sprite ring;
        [SerializeField] private Sprite line;
        [SerializeField] private Sprite shuriken;
        [SerializeField] private Sprite wave;

        [Header("Chain")]
        [SerializeField, Min(0)] private int chainTargets = 2;
        [SerializeField, Min(0)] private float chainRange = 3f;
        [SerializeField, Min(0)] private float chainDamage = 0.7f;
        [Header("Shuriken")]
        [SerializeField, Min(1)] private int shurikenPierce = 3;
        [SerializeField, Min(1)] private float shurikenSpeed = 15f;
        [Header("Explosion")]
        [SerializeField, Min(0)] private float explosionRadius = 1.9f;
        [SerializeField, Min(0)] private float explosionDamage = 0.7f;
        [SerializeField, Min(0)] private float explosionKnock = 1.3f;
        [Header("Midas")]
        [SerializeField, Min(0)] private float midasRadius = 1.7f;
        [Header("Frost")]
        [SerializeField, Min(0)] private float frostRadius = 2.1f;
        [SerializeField, Min(0)] private float frostSeconds = 2.2f;

        private static readonly Color Ice = new Color(0.55f, 0.9f, 1f), Gold = new Color(1f, 0.85f, 0.25f),
            Fire = new Color(1f, 0.5f, 0.15f), Pink = new Color(1f, 0.5f, 0.62f);

        private ComponentPool<FlashSprite> flashes;
        private ComponentPool<Projectile> projectiles;
        private BugSpawner bugs;
        private PondView pond;
        private UpgradeManager upgrades;

        public void Initialize(BugSpawner bugSpawner, PondView pondView, UpgradeManager upgradeManager)
        {
            bugs = bugSpawner;
            pond = pondView;
            upgrades = upgradeManager;
            flashes = new ComponentPool<FlashSprite>(flashPrefab, transform, 12);
            projectiles = new ComponentPool<Projectile>(projectilePrefab, transform, 6);
        }

        /// <summary>Effects that must be in place before the hit lands, so that the hit itself profits from them.</summary>
        public void BeforeHit(FrogPower power, Vector3 position)
        {
            if (power == FrogPower.Midas)
            {
                foreach (BugController bug in bugs.ActiveBugs)
                    if (InRadius(bug, position, midasRadius)) bug.Gild();
                Ring(position, midasRadius, Gold);
            }
            else if (power == FrogPower.Frost)
            {
                foreach (BugController bug in bugs.ActiveBugs)
                    if (InRadius(bug, position, frostRadius)) bug.Freeze(frostSeconds);
                Ring(position, frostRadius, Ice);
            }
        }

        /// <summary>Effects that spread from a hit to other bugs.</summary>
        public void AfterHit(FrogPower power, FrogController frog, int hitId, Vector3 position, double damage, AttackMethod method)
        {
            int jumps = power == FrogPower.Chain ? chainTargets : 0;
            if (upgrades.HasPerk(UpgradePerk.ChainAll)) jumps++;
            if (jumps > 0) Chain(frog, hitId, position, damage * chainDamage, method, jumps);

            if (power == FrogPower.Explosion)
            {
                Ring(position, explosionRadius, Fire);
                pond.Shake(0.12f);
                DamageArea(position, explosionRadius, damage * explosionDamage, frog, method, hitId, explosionKnock);
            }
            else if (power == FrogPower.Shuriken && method == AttackMethod.Fling)
            {
                float start = Random.Range(0, 90);
                for (int i = 0; i < 4; i++)
                    ThrowShuriken(frog, position, Quaternion.Euler(0, 0, start + i * 90) * Vector3.up, damage * 0.5, method);
            }
        }

        public void ThrowShuriken(FrogController frog, Vector3 position, Vector2 direction, double damage, AttackMethod method) =>
            Launch(shuriken, 0.6f, 900, position, direction, shurikenSpeed, damage, shurikenPierce, frog, method, Color.white);

        /// <summary>A flying sword slash that cuts everything in its way.</summary>
        public void ThrowWave(Vector3 position, Vector2 direction, double damage, Color color) =>
            Launch(wave, 1.5f, 0, position, direction, 20, damage, int.MaxValue, null, AttackMethod.Sword, color);

        private void Launch(Sprite sprite, float size, float spin, Vector3 position, Vector2 direction, float speed, double damage,
            int pierce, FrogController frog, AttackMethod method, Color color)
        {
            projectiles.Get().Launch(sprite, size, spin, position, direction.normalized * speed, damage, pierce, frog, method,
                color, bugs, pond, projectiles.Release);
        }

        /// <summary>Damages every bug in a circle except one, optionally pushing the survivors back up.</summary>
        public void DamageArea(Vector3 center, float radius, double damage, FrogController frog, AttackMethod method,
            int ignoredId, float knock = 0)
        {
            // Backwards, because killed bugs leave the list.
            for (int i = bugs.ActiveBugs.Count - 1; i >= 0; i--)
            {
                if (i >= bugs.ActiveBugs.Count) continue;
                BugController bug = bugs.ActiveBugs[i];
                if (!InRadius(bug, center, radius)) continue;
                if (knock > 0) bug.Knock(knock);
                if (bug.SpawnId != ignoredId) bug.TakeDamage(damage, frog, method);
            }
        }

        private void Chain(FrogController frog, int hitId, Vector3 from, double damage, AttackMethod method, int jumps)
        {
            Vector3 origin = from;
            int previousId = hitId;
            for (int jump = 0; jump < jumps; jump++)
            {
                BugController best = null;
                float nearest = chainRange * chainRange;
                foreach (BugController bug in bugs.ActiveBugs)
                {
                    float distance = (bug.transform.position - from).sqrMagnitude;
                    if (!bug.IsAlive || !bug.CanBeHurtBy(method) || bug.SpawnId == hitId || bug.SpawnId == previousId || distance >= nearest) continue;
                    // Always outwards, so the chain never runs back to a bug it already hit.
                    if (jump > 0 && (bug.transform.position - origin).sqrMagnitude < (from - origin).sqrMagnitude) continue;
                    nearest = distance;
                    best = bug;
                }
                if (best == null) return;
                Vector3 to = best.transform.position;
                Line(from, to, Pink);
                previousId = best.SpawnId;
                best.TakeDamage(damage, frog, method);
                from = to;
            }
        }

        private static bool InRadius(BugController bug, Vector3 center, float radius)
        {
            float reach = radius + bug.BodyRadius;
            return bug.IsAlive && (bug.transform.position - center).sqrMagnitude <= reach * reach;
        }

        public void Ring(Vector3 position, float radius, Color color)
        {
            // See-through, so that rings never hide the bugs.
            color.a = 0.6f;
            flashes.Get().Play(ring, position, 0, Vector2.one * radius, Vector2.one * (radius * 2.1f), color, 0.35f, flashes.Release);
        }

        private void Line(Vector3 from, Vector3 to, Color color)
        {
            Vector3 offset = to - from;
            float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            flashes.Get().Play(line, (from + to) / 2, angle, new Vector2(offset.magnitude, 0.24f),
                new Vector2(offset.magnitude, 0.05f), color, 0.28f, flashes.Release);
        }

        public void Slash(Vector3 position, float angle, float size, Color color) =>
            flashes.Get().Play(wave, position, angle, Vector2.one * (size * 1.1f), Vector2.one * (size * 2.1f), color, 0.2f, flashes.Release);
    }
}
