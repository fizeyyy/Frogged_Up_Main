using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Asks before something is bought. Every question can be answered only once.</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text description;
        [SerializeField] private PriceButton confirm;
        [SerializeField] private Button cancel;
        [Tooltip("Covers the screen behind the window.")]
        [SerializeField] private Button backdrop;

        private Action confirmed;
        private float age;

        public bool IsOpen => gameObject.activeSelf;
        public RectTransform ConfirmPlace => (RectTransform)confirm.transform;

        public void Initialize()
        {
            confirm.Initialize(Confirm);
            cancel.onClick.AddListener(Close);
            backdrop.onClick.AddListener(Close);
            gameObject.SetActive(false);
        }

        public void Ask(string heading, Sprite picture, Color pictureColor, string text, Price price, Sprite currency, Action onConfirmed)
        {
            title.text = heading;
            icon.sprite = picture;
            icon.color = pictureColor;
            description.text = text;
            confirm.ShowPrice(price, currency, true);
            confirmed = onConfirmed;
            age = 0;
            gameObject.SetActive(true);
            Animate();
        }

        public void Close()
        {
            confirmed = null;
            gameObject.SetActive(false);
        }

        private void Confirm()
        {
            Action action = confirmed;
            Close();
            action?.Invoke();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            Animate();
        }

        private void Animate()
        {
            float t = Mathf.Clamp01(age / 0.22f);
            group.alpha = t;
            window.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1, Easing.OutBack(t));
        }
    }
}
