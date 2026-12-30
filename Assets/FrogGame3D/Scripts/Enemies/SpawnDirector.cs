using UnityEngine;

namespace FroggedUp
{
    /// <summary>Sends groups of bugs into the pond from outside the picture.</summary>
    public class SpawnDirector : MonoBehaviour
    {
        private const float GroupSpread = 1.4f;
        private const int Attempts = 12;

        [SerializeField] private SpawnConfig config;

        private EnemySystem enemies;
        private PlayerMotor player;
        private Arena arena;
        private float timer, countFactor;
        private int returnIndex;

        /// <param name="factor">Multiplies how many bugs come.</param>
        /// <param name="special">Used instead of the normal bugs, or null.</param>
        public void Initialize(EnemySystem enemySystem, PlayerMotor hero, Arena pond, float factor, SpawnConfig special = null)
        {
            countFactor = factor;
            if (special != null) config = special;
            enemies = enemySystem;
            player = hero;
            arena = pond;
            timer = 0.5f;
            foreach (SpawnConfig.Entry entry in config.enemies)
                if (entry.enemy != null) enemies.Prewarm(entry.enemy, entry.prewarm);
        }

        /// <param name="minutes">Age of the run.</param>
        /// <param name="sendBugs">When false, only bugs that are already there are looked after.</param>
        public void Tick(float minutes, bool sendBugs, float deltaTime)
        {
            ReturnStraggler();
            if (!sendBugs) return;
            timer -= deltaTime;
            if (timer > 0) return;
            int groupSize = Mathf.Max(1, Mathf.RoundToInt(config.groupSizeOverTime.Evaluate(minutes)));
            timer += groupSize / Mathf.Max(0.05f, config.bugsPerSecond.Evaluate(minutes) * countFactor);

            EnemyData data = Pick(minutes);
            if (data == null || !TryFindPlace(out Vector3 place)) return;
            int count = Mathf.Min(groupSize, Mathf.RoundToInt(config.maximumAliveOverTime.Evaluate(minutes) * countFactor) - enemies.Active.Count);
            for (int i = 0; i < count; i++)
            {
                Vector2 scatter = Random.insideUnitCircle * GroupSpread;
                enemies.Spawn(data, arena.Clamp(place + new Vector3(scatter.x, 0, scatter.y), data.bodyRadius));
            }
        }

        /// <summary>Checks one bug per frame, which is often enough.</summary>
        private void ReturnStraggler()
        {
            if (enemies.Active.Count == 0) return;
            returnIndex = (returnIndex + 1) % enemies.Active.Count;
            Enemy enemy = enemies.Active[returnIndex];
            // Special bugs find their own way back.
            if (enemy.Brain != null) return;
            if ((enemy.Position - player.Position).sqrMagnitude < config.returnDistance * config.returnDistance) return;
            if (TryFindPlace(out Vector3 place)) enemy.Place(place, enemy.transform.rotation);
        }

        /// <summary>A random point in the ring around the hero that is inside the pond.</summary>
        public bool TryFindPlace(out Vector3 place)
        {
            for (int i = 0; i < Attempts; i++)
            {
                Vector3 direction = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward;
                place = player.Position + direction * Random.Range(config.minimumDistance, config.maximumDistance);
                if ((arena.Clamp(place, 1) - place).sqrMagnitude < 0.0001f) return true;
            }
            place = default;
            return false;
        }

        private EnemyData Pick(float minutes)
        {
            float total = 0;
            foreach (SpawnConfig.Entry entry in config.enemies)
                if (entry.enemy != null) total += Mathf.Max(0, entry.weightOverTime.Evaluate(minutes));
            float roll = Random.value * total;
            EnemyData last = null;
            foreach (SpawnConfig.Entry entry in config.enemies)
            {
                float weight = entry.weightOverTime.Evaluate(minutes);
                if (entry.enemy == null || weight <= 0) continue;
                last = entry.enemy;
                roll -= weight;
                if (roll < 0) break;
            }
            return last;
        }
    }
}
