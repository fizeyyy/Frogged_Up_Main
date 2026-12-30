using UnityEngine;

namespace FroggedUp
{
    /// <summary>Marks an area on the ground that is about to be hit. It is full at the moment of the hit.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class Telegraph : MonoBehaviour
    {
        private const float Height = 0.18f;
        private static readonly int Progress = Shader.PropertyToID("_Progress"), Strip = Shader.PropertyToID("_Strip"), Aspect = Shader.PropertyToID("_Aspect"),
            Inner = Shader.PropertyToID("_Inner"), Cone = Shader.PropertyToID("_Cone");

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;

        public void ShowCircle(Vector3 center, float radius, float progress)
        {
            center.y = Height;
            Show(center, Quaternion.Euler(90, 0, 0), new Vector2(radius * 2, radius * 2), 0, progress);
        }

        /// <summary>Everything between two circles. The middle is safe.</summary>
        public void ShowRing(Vector3 center, float innerRadius, float radius, float progress)
        {
            center.y = Height;
            Show(center, Quaternion.Euler(90, 0, 0), new Vector2(radius * 2, radius * 2), 0, progress, innerRadius / radius);
        }

        /// <summary>A slice of a circle.</summary>
        /// <param name="angle">Its whole width in degrees.</param>
        public void ShowCone(Vector3 center, Vector3 direction, float radius, float angle, float progress)
        {
            center.y = Height;
            Show(center, Quaternion.LookRotation(Vector3.down, direction), new Vector2(radius * 2, radius * 2), 0, progress, 0, angle / 360);
        }

        /// <summary>A strip that starts at a point and leads away from it.</summary>
        public void ShowStrip(Vector3 start, Vector3 direction, float length, float width, float progress)
        {
            Vector3 center = start + direction.normalized * (length / 2);
            center.y = Height;
            Show(center, Quaternion.LookRotation(Vector3.down, direction), new Vector2(width, length), 1, progress);
        }

        /// <summary>
        /// Whether something that moves along a strip hits the hero on a part of its way. Only the hero's middle counts, like in a circle:
        /// whoever stands beside the mark is safe.
        /// </summary>
        /// <param name="toHero">From the start of the way, flat on the ground.</param>
        /// <param name="along">Where on the way the hero is hit.</param>
        public static bool HitsOnStrip(Vector3 toHero, Vector3 direction, float from, float to, float width, out float along)
        {
            // Looks at the whole part, so a slow frame cannot jump over the hero.
            along = Mathf.Clamp(Vector3.Dot(toHero, direction), from, to);
            return (toHero - direction * along).magnitude <= width / 2;
        }

        public void Hide() => gameObject.SetActive(false);

        private void Show(Vector3 center, Quaternion rotation, Vector2 size, float strip, float progress, float inner = 0, float cone = 1)
        {
            block ??= new MaterialPropertyBlock();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            transform.SetPositionAndRotation(center, rotation);
            transform.localScale = new Vector3(size.x, size.y, 1);
            block.SetFloat(Progress, Mathf.Clamp01(progress));
            block.SetFloat(Strip, strip);
            block.SetFloat(Inner, inner);
            block.SetFloat(Cone, cone);
            block.SetFloat(Aspect, size.y / size.x);
            meshRenderer.SetPropertyBlock(block);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }
    }
}
