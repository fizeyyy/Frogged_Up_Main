using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Small HUD counter for one currency. Hidden until the player owns some, to keep the HUD clean.</summary>
    public class CurrencyCounter : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private UIPunch punch;

        public void Setup(CurrencyData currency, double amount)
        {
            icon.sprite = currency.icon;
            icon.enabled = currency.icon != null;
            amountText.text = NumberFormatter.Format(amount);
            gameObject.SetActive(amount > 0);
        }

        public void SetAmount(double amount)
        {
            amountText.text = NumberFormatter.Format(amount);
            bool show = amount > 0;
            if (gameObject.activeSelf != show) gameObject.SetActive(show);
            if (show) punch.Punch();
        }
    }
}
