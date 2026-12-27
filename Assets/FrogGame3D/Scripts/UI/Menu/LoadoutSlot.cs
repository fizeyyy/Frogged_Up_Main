using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>A place in the loadout: filled, empty, or opened by a later player level.</summary>
    public class LoadoutSlot : MonoBehaviour
    {
        [SerializeField] private Image face;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject lockSign;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color emptyColor = new Color(0.65f, 0.62f, 0.55f);

        /// <param name="requiredLevel">0 when the slot is open.</param>
        public void Show(UnlockData item, int requiredLevel, string caption)
        {
            face.color = item != null ? item.color : emptyColor;
            icon.enabled = item != null;
            if (item != null) icon.sprite = item.icon;
            lockSign.SetActive(requiredLevel > 0);
            label.text = requiredLevel > 0 ? $"LV {requiredLevel}" : caption;
        }
    }
}
