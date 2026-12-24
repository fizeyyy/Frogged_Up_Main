using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Lists the upgrades that belong to one tab.</summary>
    public class UpgradePage : DockPage
    {
        [Tooltip("Only upgrades with this tab are listed.")]
        [SerializeField] private UpgradeTab tab;
        [SerializeField] private string subtitle;
        [SerializeField] private UpgradeCard cardPrefab;
        [SerializeField] private Transform cardRoot;
        [Tooltip("Optional. The main frog's own row, above the upgrades.")]
        [SerializeField] private MainFrogCard mainFrogCard;

        private readonly List<UpgradeCard> cards = new List<UpgradeCard>();
        private readonly List<UpgradeData> upgrades = new List<UpgradeData>();

        public UpgradeTab Tab => tab;
        public override string Subtitle => subtitle;
        public override bool UsesBuyAmount => true;

        protected override void OnInitialize()
        {
            if (mainFrogCard != null) mainFrogCard.Setup(Context, Dock);
            foreach (UpgradeData upgrade in Context.Database.upgrades)
                if (upgrade != null && upgrade.tab == tab) upgrades.Add(upgrade);
            upgrades.Sort((a, b) => a.sortOrder != b.sortOrder
                ? a.sortOrder.CompareTo(b.sortOrder) : a.baseCost.CompareTo(b.baseCost));

            foreach (UpgradeData upgrade in upgrades)
            {
                UpgradeCard card = Instantiate(cardPrefab, cardRoot);
                card.Setup(Context, upgrade, Dock);
                cards.Add(card);
            }
        }

        public override int CountAffordable()
        {
            int count = mainFrogCard != null && mainFrogCard.CanBuy ? 1 : 0;
            foreach (UpgradeData upgrade in upgrades)
                if (Context.Upgrades.CanPurchase(upgrade)) count++;
            return count;
        }

        public override RectTransform FindTutorialTarget()
        {
            for (int i = 0; i < upgrades.Count; i++)
                if (Context.Upgrades.CanPurchase(upgrades[i]))
                    return IsVisible(cards[i].BuyTarget) ? cards[i].BuyTarget : null;
            return null;
        }

        public bool Sells(StatType stat) => upgrades.Exists(upgrade => upgrade.stat == stat);

        /// <summary>The buy button of the upgrade of a stat, or null when it is not for sale or scrolled out of sight.</summary>
        public RectTransform FindBuyTarget(StatType stat)
        {
            for (int i = 0; i < upgrades.Count; i++)
                if (upgrades[i].stat == stat && Context.Upgrades.CanPurchase(upgrades[i]))
                    return IsVisible(cards[i].BuyTarget) ? cards[i].BuyTarget : null;
            return null;
        }

        /// <summary>Scrolls the upgrade of a stat to the top of the list.</summary>
        public void ScrollTo(StatType stat)
        {
            int index = upgrades.FindIndex(upgrade => upgrade.stat == stat);
            ScrollRect scroll = GetComponentInChildren<ScrollRect>();
            if (index < 0 || scroll == null) return;
            Canvas.ForceUpdateCanvases();
            RectTransform content = scroll.content, card = (RectTransform)cards[index].transform;
            float top = content.InverseTransformPoint(card.TransformPoint(new Vector3(0, card.rect.yMax, 0))).y;
            scroll.StopMovement();
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Max(0, content.rect.yMax - top));
        }

        public override void Refresh()
        {
            if (mainFrogCard != null) mainFrogCard.Refresh();
            foreach (UpgradeCard card in cards) card.Refresh();
        }
    }
}
