using UnityEngine;
using UnityEngine.EventSystems;

namespace FroggedUp
{
    /// <summary>
    /// A joystick that appears wherever the thumb lands. Sits on an invisible image that covers the screen,
    /// behind all buttons.
    /// </summary>
    public class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform stick;
        [SerializeField] private RectTransform knob;
        [Tooltip("How far the knob moves, in canvas units.")]
        [SerializeField, Min(10)] private float reach = 130f;
        [Tooltip("Share of the reach that counts as no movement.")]
        [SerializeField, Range(0, 0.9f)] private float deadZone = 0.12f;

        private const int NoPointer = int.MinValue;
        private RectTransform area;
        private int pointer = NoPointer;
        private Vector2 origin;

        /// <summary>Direction with a length from 0 to 1.</summary>
        public Vector2 Value { get; private set; }

        private void Awake()
        {
            area = (RectTransform)transform;
            Release();
        }

        private void OnDisable() => Release();

        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != NoPointer || !TryGetPoint(data, out origin)) return;
            pointer = data.pointerId;
            stick.localPosition = origin;
            knob.localPosition = Vector3.zero;
            stick.gameObject.SetActive(true);
        }

        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != pointer || !TryGetPoint(data, out Vector2 point)) return;
            Vector2 offset = point - origin;
            // The joystick follows a thumb that slides too far, so turning back reacts at once.
            if (offset.magnitude > reach)
            {
                origin = point - offset.normalized * reach;
                offset = point - origin;
                stick.localPosition = origin;
            }
            knob.localPosition = offset;
            float strength = Mathf.InverseLerp(deadZone, 1, offset.magnitude / reach);
            Value = offset.normalized * strength;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == pointer) Release();
        }

        private void Release()
        {
            pointer = NoPointer;
            Value = Vector2.zero;
            if (stick != null) stick.gameObject.SetActive(false);
        }

        private bool TryGetPoint(PointerEventData data, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out point);
    }
}
