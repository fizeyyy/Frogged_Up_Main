using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Draws the bubbles of all bugs, one draw call for each colour. No objects, because there can be a hundred.</summary>
    public class SwarmBubbles : MonoBehaviour
    {
        private const int Maximum = 256;
        private static readonly int Tint = Shader.PropertyToID("_Color");

        [SerializeField] private Mesh mesh;
        [SerializeField] private Material material;
        [SerializeField] private AttackPalette palette;
        [Tooltip("Size compared with the bug's body.")]
        [SerializeField, Min(0.5f)] private float size = 1.75f;
        [SerializeField] private float height = 0.5f;

        private readonly Matrix4x4[][] matrices = new Matrix4x4[SwarmMemory.Kinds][];
        private readonly int[] counts = new int[SwarmMemory.Kinds];
        private MaterialPropertyBlock block;
        private EnemySystem enemies;

        public void Initialize(EnemySystem enemySystem)
        {
            enemies = enemySystem;
            block = new MaterialPropertyBlock();
            for (int i = 0; i < matrices.Length; i++) matrices[i] = new Matrix4x4[Maximum];
        }

        public void Draw()
        {
            System.Array.Clear(counts, 0, counts.Length);
            IReadOnlyList<Enemy> active = enemies.Active;
            for (int i = 0; i < active.Count; i++)
            {
                Enemy enemy = active[i];
                if (!enemy.HasBubble) continue;
                int kind = (int)enemy.Resisted;
                if (counts[kind] >= Maximum) continue;
                float wobble = 1 + Mathf.Sin(Time.time * 4 + enemy.SpawnId) * 0.05f, width = enemy.Data.bodyRadius * size * 2;
                matrices[kind][counts[kind]++] = Matrix4x4.TRS(enemy.Position + Vector3.up * (height + enemy.Data.bodyRadius * 0.2f), Quaternion.identity,
                    new Vector3(width * wobble, width / wobble, width * wobble));
            }
            for (int kind = 0; kind < counts.Length; kind++)
            {
                if (counts[kind] == 0) continue;
                block.SetColor(Tint, palette.GetColor((AttackKind)kind));
                var parameters = new RenderParams(material) { matProps = block, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200) };
                Graphics.RenderMeshInstanced(parameters, mesh, 0, matrices[kind], counts[kind]);
            }
        }
    }
}
