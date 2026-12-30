using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Finds bugs near a point without looking at all of them. Rebuilt every frame and free of allocations
    /// once it has grown to the size of the swarm.
    /// </summary>
    public class SpatialGrid
    {
        private const int Buckets = 1024;

        private readonly float cellSize;
        private readonly int[] first = new int[Buckets];
        private int[] next = new int[256];
        private Vector2Int[] cells = new Vector2Int[256];
        // A copy, because bugs die between two rebuilds.
        private Enemy[] items = new Enemy[256];

        public SpatialGrid(float size)
        {
            cellSize = size;
            // Empty until the first rebuild. Zeros would link entry 0 to itself, and a search would never end.
            System.Array.Fill(first, -1);
        }

        public void Rebuild(IReadOnlyList<Enemy> enemies)
        {
            if (next.Length < enemies.Count)
            {
                int capacity = Mathf.NextPowerOfTwo(enemies.Count);
                next = new int[capacity];
                cells = new Vector2Int[capacity];
                items = new Enemy[capacity];
            }
            System.Array.Fill(first, -1);
            for (int i = 0; i < enemies.Count; i++)
            {
                items[i] = enemies[i];
                if (enemies[i].IsHidden) continue;
                cells[i] = GetCell(enemies[i].Position);
                int bucket = GetBucket(cells[i]);
                next[i] = first[bucket];
                first[bucket] = i;
            }
        }

        /// <summary>Fills the list with every living bug whose body touches the circle. Bugs added since the last rebuild are missing.</summary>
        public void Find(Vector3 center, float radius, float largestBody, List<Enemy> results)
        {
            results.Clear();
            Vector3 reach = new Vector3(radius + largestBody, 0, radius + largestBody);
            Vector2Int low = GetCell(center - reach), high = GetCell(center + reach);
            for (int x = low.x; x <= high.x; x++)
            for (int y = low.y; y <= high.y; y++)
            {
                var cell = new Vector2Int(x, y);
                for (int i = first[GetBucket(cell)]; i >= 0; i = next[i])
                {
                    // Different cells can share a bucket.
                    if (cells[i] != cell) continue;
                    Enemy enemy = items[i];
                    if (!enemy.IsAlive) continue;
                    float distance = radius + enemy.Data.bodyRadius;
                    Vector3 offset = enemy.Position - center;
                    offset.y = 0;
                    if (offset.sqrMagnitude <= distance * distance) results.Add(enemy);
                }
            }
        }

        private Vector2Int GetCell(Vector3 position) =>
            new Vector2Int(Mathf.FloorToInt(position.x / cellSize), Mathf.FloorToInt(position.z / cellSize));

        private static int GetBucket(Vector2Int cell) => (cell.x * 73856093 ^ cell.y * 19349663) & (Buckets - 1);
    }
}
