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

        /// <summary>How far something can go straight on before it reaches the shore.</summary>
        /// <param name="direction">Flat and 1 long.</param>
        public float GetRoom(Vector3 from, Vector3 direction, float margin, float maximum)
        {
            Vector3 offset = from - transform.position;
            offset.y = 0;
            float limit = Mathf.Max(0, radius - margin), towards = Vector3.Dot(offset, direction);
            float root = towards * towards - offset.sqrMagnitude + limit * limit;
            return root <= 0 ? 0 : Mathf.Clamp(Mathf.Sqrt(root) - towards, 0, maximum);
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
