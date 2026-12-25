using UnityEngine;

namespace FroggedUp
{
    /// <summary>Looks down at the hero from a fixed angle. Moves back on narrow screens, so the same width is always visible.</summary>
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        [Tooltip("Angle below the horizon. 90 = straight down.")]
        [SerializeField, Range(30, 90)] private float pitch = 58f;
        [Tooltip("World units that fit across the screen at the hero's position.")]
        [SerializeField, Min(4)] private float visibleWidth = 12f;
        [Tooltip("The camera never comes closer than this, which matters on wide screens.")]
        [SerializeField, Min(5)] private float minimumDistance = 20f;
        [Tooltip("Seconds the camera takes to catch up.")]
        [SerializeField, Min(0)] private float smoothTime = 0.15f;

        private Camera view;
        private Transform target;
        private Vector3 focus, velocity;
        private float shake;

        public void Initialize(Transform follow)
        {
            view = GetComponent<Camera>();
            target = follow;
            focus = target.position;
            Place();
        }

        /// <summary>1 = a hard shake. Weaker shakes never add up to more than the strongest one.</summary>
        public void Shake(float strength) => shake = Mathf.Max(shake, strength);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0) return;
            focus = Vector3.SmoothDamp(focus, target.position, ref velocity, smoothTime, Mathf.Infinity, deltaTime);
            shake = Mathf.MoveTowards(shake, 0, deltaTime * 2.5f);
            Place();
        }

        private void Place()
        {
            float halfWidthAtOne = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect;
            float distance = Mathf.Max(minimumDistance, visibleWidth * 0.5f / halfWidthAtOne);
            Quaternion rotation = Quaternion.Euler(pitch, 0, 0);
            Vector3 offset = rotation * (Random.insideUnitCircle * (shake * 0.35f));
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance + offset, rotation);
        }
    }
}
