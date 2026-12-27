using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>A button that shows a price, or what else it does. Stays clickable when the player cannot pay, so it can say why.</summary>
    public class PriceButton : MonoBehaviour
    {
        /// <summary>Shorter than anybody wants to buy twice, longer than a double tap by accident.</summary>
        private const float Pause = 0.2f;

        [SerializeField] private Button button;
        [SerializeField] private Image face;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color buyColor = new Color(0.71f, 0.88f, 0.29f);
        [SerializeField] private Color actionColor = new Color(0.5f, 0.82f, 0.96f);
        [SerializeField] private Color idleColor = new Color(0.76f, 0.73f, 0.66f);
        [SerializeField] private Color poorTextColor = new Color(1f, 0.55f, 0.5f);

        private float lastClick = float.MinValue;

        public void Initialize(Action clicked) => button.onClick.AddListener(() =>
        {
            if (Time.unscaledTime - lastClick < Pause) return;
            lastClick = Time.unscaledTime;
            clicked();
        });

        public void ShowPrice(Price price, Sprite currency, bool affordable)
        {
            Show(price.amount.ToString("N0"), affordable ? buyColor : idleColor, true);
            icon.sprite = currency;
            icon.gameObject.SetActive(true);
            label.color = affordable ? Color.white : poorTextColor;
        }

        /// <summary>Something that costs nothing, such as equipping.</summary>
        public void ShowAction(string text, bool highlighted = false) => Show(text, highlighted ? buyColor : actionColor, true);

        /// <summary>A state. The button does nothing.</summary>
        public void ShowState(string text) => Show(text, idleColor, false);

        private void Show(string text, Color color, bool usable)
        {
            icon.gameObject.SetActive(false);
            label.text = text;
            label.color = Color.white;
            face.color = color;
            button.interactable = usable;
        }
    }
}
