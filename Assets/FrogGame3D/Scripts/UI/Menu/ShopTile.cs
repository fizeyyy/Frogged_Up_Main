using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>One thing in the shop. A tap selects it; buying happens with the page's button.</summary>
    public class ShopTile : MonoBehaviour
    {
        [SerializeField] private Button button;
        [Tooltip("Visible around the selected tile.")]
        [SerializeField] private Image selection;
        [SerializeField] private Image band;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image priceIcon;
        [SerializeField] private TMP_Text price;
        [Tooltip("Shown on what is worn right now.")]
        [SerializeField] private GameObject check;
        [SerializeField] private UIPunch punch;

        /// <param name="index">Decides how crooked the tile hangs.</param>
        public void Initialize(int index, Action clicked)
        {
            transform.localRotation = Quaternion.Euler(0, 0, (index * 3 % 5 - 2) * 0.6f);
            button.onClick.AddListener(() => clicked());
        }

        public void ShowContent(string caption, Sprite picture, Color pictureColor, Color bandColor)
        {
            title.text = caption;
            icon.sprite = picture;
            icon.color = pictureColor;
            band.color = bandColor;
        }

        /// <param name="currency">Empty when no price is shown.</param>
        public void ShowState(string text, Sprite currency, bool worn)
        {
            price.text = text;
            priceIcon.gameObject.SetActive(currency != null);
            priceIcon.sprite = currency;
            check.SetActive(worn);
        }

        /// <summary>Darkens the picture of something the player level does not allow yet.</summary>
        public void SetLocked(bool locked)
        {
            icon.CrossFadeColor(locked ? new Color(0.45f, 0.42f, 0.4f) : Color.white, 0, true, false);
            band.CrossFadeColor(locked ? new Color(0.6f, 0.58f, 0.55f) : Color.white, 0, true, false);
        }

        public void SetSelected(bool selected)
        {
            if (selected && !selection.enabled) punch.Punch();
            selection.enabled = selected;
        }
    }
}
