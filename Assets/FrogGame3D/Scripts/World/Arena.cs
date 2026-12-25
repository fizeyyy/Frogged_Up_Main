using UnityEngine;

namespace FroggedUp
{
    /// <summary>The round pond everything happens in. Its centre is this object's position.</summary>
    public class Arena : MonoBehaviour
    {
        [Tooltip("Distance from the centre to the shore.")]
        [SerializeField, Min(5)] private float radius = 32f;

        public float Radius => radius;

        /// <summary>The closest point inside the pond, at least margin away from the shore. Keeps the height.</summary>
        public Vector3 Clamp(Vector3 position, float margin = 0)
        {
            Vector3 offset = position - transform.position;
            float height = offset.y;
            offset.y = 0;
            offset = Vector3.ClampMagnitude(offset, Mathf.Max(0, radius - margin));
            offset.y = height;
            return transform.position + offset;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 previous = transform.position + Vector3.forward * radius;
            for (int i = 1; i <= 64; i++)
            {
                Vector3 next = transform.position + Quaternion.Euler(0, i * 360f / 64, 0) * Vector3.forward * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
