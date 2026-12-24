using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Lists every frog in the database.</summary>
    public class FrogPage : DockPage
    {
        [SerializeField] private FrogCard cardPrefab;
        [SerializeField] private Transform cardRoot;
        [SerializeField] private FrogInfoPopup infoPopup;

        private readonly List<FrogCard> cards = new List<FrogCard>();
        private readonly List<FrogData> frogs = new List<FrogData>();

        public override string Subtitle => $"Spots {Context.Frogs.LivingFrogs.Count} / {Context.Upgrades.UnlockedSlots}";

        protected override void OnInitialize()
        {
            foreach (FrogData frog in Context.Database.frogs)
                if (frog != null && frog.availableInShop) frogs.Add(frog);
            frogs.Sort((a, b) => a.sortOrder != b.sortOrder
                ? a.sortOrder.CompareTo(b.sortOrder) : a.purchaseCost.CompareTo(b.purchaseCost));

            foreach (FrogData frog in frogs)
            {
                FrogCard card = Instantiate(cardPrefab, cardRoot);
                card.Setup(Context, frog, infoPopup.ShowType);
                cards.Add(card);
            }
        }

        public override int CountAffordable()
        {
            int count = 0;
            foreach (FrogData frog in frogs)
                if (Context.Shop.GetStatus(frog) == PurchaseStatus.Available) count++;
            return count;
        }

        public override RectTransform FindTutorialTarget()
        {
            for (int i = 0; i < frogs.Count; i++)
                if (Context.Shop.GetStatus(frogs[i]) == PurchaseStatus.Available)
                    return IsVisible(cards[i].BuyTarget) ? cards[i].BuyTarget : null;
            return null;
        }

        public override void Refresh()
        {
            foreach (FrogCard card in cards) card.Refresh();
        }
    }
}
