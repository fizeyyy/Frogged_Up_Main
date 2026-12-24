using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Two-tone purchase button: the price on top, what you get below.</summary>
    [RequireComponent(typeof(Button))]
    public class BuyButton : MonoBehaviour
    {
        [SerializeField] private Image body;
        [SerializeField] private Image priceStrip;
        [SerializeField] private Image priceIcon;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text detailText;
        [Tooltip("Used instead of price and details when there is nothing to buy.")]
        [SerializeField] private TMP_Text messageText;

        [Header("Colours")]
        [SerializeField] private Color bodyColor = new Color(1f, 0.55f, 0.15f);
        [SerializeField] private Color stripColor = new Color(0.78f, 0.27f, 0.08f);
        [SerializeField] private Color disabledBody = new Color(0.5f, 0.55f, 0.58f);
        [SerializeField] private Color disabledStrip = new Color(0.33f, 0.38f, 0.41f);

        private Button button;
        public Button Button => button != null ? button : button = GetComponent<Button>();

        public void SetIcon(Sprite sprite) => priceIcon.sprite = sprite;

        public void ShowPrice(double price, string details, bool affordable)
        {
            SetLayout(true, affordable);
            priceText.text = NumberFormatter.Format(price);
            detailText.text = details;
        }

        public void ShowMessage(string message)
        {
            SetLayout(false, false);
            messageText.text = message;
        }

        private void SetLayout(bool price, bool usable)
        {
            priceStrip.gameObject.SetActive(price);
            detailText.gameObject.SetActive(price);
            messageText.gameObject.SetActive(!price);
            Button.interactable = usable;
            body.color = usable ? bodyColor : disabledBody;
            priceStrip.color = usable ? stripColor : disabledStrip;
        }
    }
}
