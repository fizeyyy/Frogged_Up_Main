using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>The bright arc a sword leaves in the air. Its mesh covers exactly the area that was hit.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SlashEffect : MonoBehaviour
    {
        private const int Segments = 28;
        private static readonly int Progress = Shader.PropertyToID("_Progress"), Tint = Shader.PropertyToID("_Color");

        [SerializeField, Min(0.05f)] private float seconds = 0.26f;
        [Tooltip("Inner edge compared with the reach.")]
        [SerializeField, Range(0, 0.95f)] private float innerEdge = 0.35f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Mesh mesh;
        private Action<SlashEffect> finished;
        private float meshArc = -1, age;
        private Color color;

        /// <param name="side">1 sweeps from right to left, -1 the other way.</param>
        public void Play(Vector3 position, Quaternion rotation, float reach, float arc, float side, Color tint, Action<SlashEffect> onFinished)
        {
            if (!Mathf.Approximately(meshArc, arc)) BuildMesh(arc);
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = new Vector3(side * reach, reach, reach);
            color = tint;
            finished = onFinished;
            age = 0;
            Apply();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= seconds) finished(this);
            else Apply();
        }

        private void Apply()
        {
            block ??= new MaterialPropertyBlock();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            block.SetFloat(Progress, age / seconds);
            block.SetColor(Tint, color);
            meshRenderer.SetPropertyBlock(block);
        }

        /// <summary>A flat arc of radius 1 around forward. u runs along the swing, v from the inner to the outer edge.</summary>
        private void BuildMesh(float arc)
        {
            meshArc = arc;
            if (mesh == null)
            {
                mesh = new Mesh { name = "Slash" };
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }
            var vertices = new Vector3[(Segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[Segments * 6];
            for (int i = 0; i <= Segments; i++)
            {
                float t = (float)i / Segments;
                Vector3 direction = Quaternion.Euler(0, Mathf.Lerp(arc / 2, -arc / 2, t), 0) * Vector3.forward;
                vertices[i * 2] = direction * innerEdge;
                vertices[i * 2 + 1] = direction;
                uv[i * 2] = new Vector2(t, 0);
                uv[i * 2 + 1] = new Vector2(t, 1);
                if (i == Segments) break;
                int a = i * 2, c = i * 6;
                triangles[c] = a; triangles[c + 1] = a + 1; triangles[c + 2] = a + 2;
                triangles[c + 3] = a + 2; triangles[c + 4] = a + 1; triangles[c + 5] = a + 3;
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
