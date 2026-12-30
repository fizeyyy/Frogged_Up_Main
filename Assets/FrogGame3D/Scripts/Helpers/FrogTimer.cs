using UnityEngine;

namespace FroggedUp
{
    /// <summary>A ring on the ground around a helper frog that runs out with the time it stays.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class FrogTimer : MonoBehaviour
    {
        /// <summary>Above the lily pads, below the marks of the boss.</summary>
        private const float Height = 0.15f;
        private static readonly int Tint = Shader.PropertyToID("_Color"), Progress = Shader.PropertyToID("_Progress"), Inner = Shader.PropertyToID("_Inner"),
            Part = Shader.PropertyToID("_Cone");

        [SerializeField, Min(0.1f)] private float radius = 0.95f;
        [Tooltip("Where the ring begins, compared with its radius.")]
        [SerializeField, Range(0, 1)] private float inner = 0.74f;
        [SerializeField] private Color normal = new Color(0.55f, 0.92f, 1f);
        [Tooltip("Blinks in this colour when the frog is about to leave.")]
        [SerializeField] private Color ending = new Color(1f, 0.75f, 0.15f);

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;

        /// <param name="share">Time that is left, from 0 to 1.</param>
        /// <param name="isEnding">Blinks.</param>
        public void Show(Vector3 frog, float share, bool isEnding)
        {
            block ??= new MaterialPropertyBlock();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            frog.y = Height;
            transform.SetPositionAndRotation(frog, Quaternion.Euler(90, 0, 0));
            transform.localScale = new Vector3(radius * 2, radius * 2, 1);
            Color color = isEnding ? ending : normal;
            if (isEnding) color.a *= 0.55f + 0.45f * Mathf.Sin(Time.time * 12);
            block.SetColor(Tint, color);
            block.SetFloat(Progress, 1);
            block.SetFloat(Inner, inner);
            block.SetFloat(Part, Mathf.Clamp01(share));
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
