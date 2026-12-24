using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Squeezes a button while pressed and reports clicks for sound.</summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public static event Action Clicked;

        private Button button;
        private float target = 1;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        private void OnEnable()
        {
            target = 1;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button.IsInteractable()) target = 0.9f;
        }

        public void OnPointerUp(PointerEventData eventData) => target = 1;

        private void Update()
        {
            float scale = Mathf.Lerp(transform.localScale.x, target, 1 - Mathf.Exp(-25 * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
