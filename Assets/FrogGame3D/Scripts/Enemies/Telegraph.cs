using UnityEngine;

namespace FroggedUp
{
    /// <summary>Marks an area on the ground that is about to be hit. It is full at the moment of the hit.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class Telegraph : MonoBehaviour
    {
        private const float Height = 0.18f;
        private static readonly int Progress = Shader.PropertyToID("_Progress"), Strip = Shader.PropertyToID("_Strip"), Aspect = Shader.PropertyToID("_Aspect");

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;

        public void ShowCircle(Vector3 center, float radius, float progress)
        {
            center.y = Height;
            Show(center, Quaternion.Euler(90, 0, 0), new Vector2(radius * 2, radius * 2), 0, progress);
        }

        /// <summary>A strip that starts at a point and leads away from it.</summary>
        public void ShowStrip(Vector3 start, Vector3 direction, float length, float width, float progress)
        {
            Vector3 center = start + direction.normalized * (length / 2);
            center.y = Height;
            Show(center, Quaternion.LookRotation(Vector3.down, direction), new Vector2(width, length), 1, progress);
        }

        public void Hide() => gameObject.SetActive(false);

        private void Show(Vector3 center, Quaternion rotation, Vector2 size, float strip, float progress)
        {
            block ??= new MaterialPropertyBlock();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            transform.SetPositionAndRotation(center, rotation);
            transform.localScale = new Vector3(size.x, size.y, 1);
            block.SetFloat(Progress, Mathf.Clamp01(progress));
            block.SetFloat(Strip, strip);
            block.SetFloat(Aspect, size.y / size.x);
            meshRenderer.SetPropertyBlock(block);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }
    }
}
