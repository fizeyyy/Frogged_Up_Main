using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>One card of a level-up offer.</summary>
    public class CardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image band;
        [SerializeField] private Image levelTag;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [Tooltip("Behind portraits. Symbols lie directly on the colour.")]
        [SerializeField] private GameObject paper;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text level;
        [SerializeField] private Color newColor = new Color(0.95f, 0.45f, 0.1f);
        [SerializeField] private Color levelColor = new Color(0.35f, 0.4f, 0.45f);

        public void Initialize(Action clicked) => button.onClick.AddListener(() => clicked());

        public void Show(RunCard card, CardDeck deck, Color color)
        {
            // 0 when the card is new in this run.
            int ownedLevel = deck.GetLevel(card);
            band.color = levelTag.color = color;
            icon.sprite = card.icon;
            icon.enabled = card.icon != null;
            title.text = card.title;
            paper.SetActive(card is HelperCard);
            description.text = card.Describe(ownedLevel + 1, other => deck.GetLevel(other) > 0);
            bool repeatable = card.MaximumLevel == int.MaxValue;
            level.text = repeatable ? "" : ownedLevel == 0 ? "NEW" : ownedLevel + 1 >= card.MaximumLevel ? "MAX" : $"LV {ownedLevel + 1}";
            level.color = ownedLevel == 0 ? newColor : levelColor;
            levelTag.enabled = !repeatable;
        }
    }
}
