using System;
using System.Collections.Generic;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>
    /// Sells cosmetics, coins and diamonds. A selected cosmetic is tried on by the frog above the page; leaving without buying
    /// takes it off again.
    /// </summary>
    public class ShopPage : MenuPage
    {
        [Serializable]
        private class Tab
        {
            public Button button;
            public Image face;
            [Tooltip("Not used for the treasury.")]
            public CosmeticSlot slot;
            public bool isTreasury;
            public GameObject notice;
        }

        [Header("Shop")]
        [SerializeField] private List<Tab> tabs = new List<Tab>();
        [SerializeField] private Color tabColor = new Color(0.76f, 0.7f, 0.56f);
        [SerializeField] private Color openTabColor = new Color(0.96f, 0.66f, 0.23f);
        [SerializeField] private ShopTile tilePrefab;
        [SerializeField] private ScrollRect list;
        [SerializeField] private TMP_Text itemName;
        [SerializeField] private TMP_Text itemDescription;
        [SerializeField] private PriceButton action;
        [SerializeField] private Color offerColor = new Color(0.31f, 0.8f, 0.58f);

        private readonly List<ShopTile> tiles = new List<ShopTile>();
        private readonly List<GameDataAsset> items = new List<GameDataAsset>();
        private Tab open;
        private int selected;

        private GameDataAsset Selected => items[selected];

        protected override void OnInitialize()
        {
            foreach (Tab tab in tabs)
            {
                Tab current = tab;
                tab.button.onClick.AddListener(() => Show(current));
            }
            action.Initialize(Act);
        }

        protected override void OnOpen() => Show(tabs[0]);

        protected override void OnClose()
        {
            Context.Dialog.Close();
            Context.Stage.ShowsBack = false;
            Context.Stage.Outfit.Wear(Account);
        }

        private void Show(Tab tab)
        {
            open = tab;
            items.Clear();
            if (tab.isTreasury) items.AddRange(Context.Config.offers);
            else items.AddRange(Context.Config.cosmetics.FindAll(item => item.slot == tab.slot));
            while (tiles.Count < items.Count)
            {
                int index = tiles.Count;
                ShopTile tile = Instantiate(tilePrefab, list.content);
                tile.Initialize(index, () => Select(index));
                tiles.Add(tile);
            }
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].gameObject.SetActive(i < items.Count);
                if (i >= items.Count) continue;
                if (items[i] is CosmeticData cosmetic) tiles[i].ShowContent(cosmetic.displayName, cosmetic.icon, cosmetic.iconColor, cosmetic.rarity.ToColor());
                else if (items[i] is OfferData offer) tiles[i].ShowContent(offer.displayName, offer.icon, Color.white, offerColor);
            }
            foreach (Tab other in tabs) other.face.color = other == open ? openTabColor : tabColor;
            Context.Stage.ShowsBack = !tab.isTreasury && tab.slot == CosmeticSlot.Cape;
            list.verticalNormalizedPosition = 1;
            // Starts with what the frog wears.
            Select(Mathf.Max(0, items.FindIndex(item => item is CosmeticData cosmetic && Account.IsWorn(cosmetic))));
        }

        private void Select(int index)
        {
            selected = index;
            Refresh();
        }

        protected override void Refresh()
        {
            for (int i = 0; i < items.Count; i++)
            {
                tiles[i].SetSelected(i == selected);
                if (items[i] is CosmeticData cosmetic)
                {
                    bool owned = Account.Owns(cosmetic), worn = Account.IsWorn(cosmetic);
                    tiles[i].ShowState(worn ? "EQUIPPED" : owned ? "OWNED" : cosmetic.price.amount.ToString("N0"),
                        owned ? null : Context.Config.GetIcon(cosmetic.price.currency), worn);
                }
                else if (items[i] is OfferData offer)
                    tiles[i].ShowState(!offer.daily ? offer.price.amount.ToString("N0") : Account.IsAvailable(offer) ? "FREE" : "TOMORROW",
                        offer.daily ? null : Context.Config.GetIcon(offer.price.currency), false);
            }
            foreach (Tab tab in tabs) tab.notice.SetActive(tab.isTreasury && HasGift(Account));

            itemName.text = Selected.displayName;
            itemDescription.text = Selected.description;
            if (Selected is CosmeticData chosen)
            {
                TryOn(chosen);
                if (Account.IsWorn(chosen)) action.ShowState("EQUIPPED");
                else if (Account.Owns(chosen)) action.ShowAction("EQUIP");
                else action.ShowPrice(chosen.price, Context.Config.GetIcon(chosen.price.currency), Account.CanAfford(chosen.price));
            }
            else if (Selected is OfferData offer)
            {
                Context.Stage.Outfit.Wear(Account);
                if (!offer.daily) action.ShowPrice(offer.price, Context.Config.GetIcon(offer.price.currency), Account.CanAfford(offer.price));
                else if (Account.IsAvailable(offer)) action.ShowAction("CLAIM", true);
                else action.ShowState("TOMORROW");
            }
        }

        private void TryOn(CosmeticData item)
        {
            CosmeticData Pick(CosmeticSlot slot) => item.slot == slot ? item : Account.GetWorn(slot);
            Context.Stage.Outfit.Wear(Pick(CosmeticSlot.Skin), Pick(CosmeticSlot.Hat), Pick(CosmeticSlot.Cape), Pick(CosmeticSlot.Blade));
        }

        private void Act()
        {
            if (Selected is CosmeticData cosmetic)
            {
                if (!Account.Owns(cosmetic))
                    Ask(cosmetic.icon, cosmetic.iconColor, cosmetic.price, () => Context.Report(Account.Buy(cosmetic), $"{cosmetic.displayName} on", SoundId.Reward));
                else if (Account.Wear(cosmetic)) Context.Sounds.Play(SoundId.FrogPurchased);
            }
            else if (Selected is OfferData offer)
            {
                void Buy() => Context.Report(Account.Buy(offer), GetContent(offer), SoundId.Reward);
                if (offer.daily) Buy();
                else Ask(offer.icon, Color.white, offer.price, Buy);
            }
        }

        private void Ask(Sprite picture, Color color, Price price, Action buy)
        {
            // Asking first would be a waste of time when the answer cannot be yes.
            if (!Account.CanAfford(price))
            {
                Context.Report(price.currency == Currency.Coins ? PurchaseResult.NotEnoughCoins : PurchaseResult.NotEnoughDiamonds, null, SoundId.BugTap);
                return;
            }
            Context.Dialog.Ask(Selected.displayName, picture, color, $"Buy for {MenuContext.Format(price)}?", price, Context.Config.GetIcon(price.currency), buy);
        }

        private static string GetContent(OfferData offer)
        {
            string coins = offer.coins > 0 ? $"+{offer.coins:N0} coins" : "", diamonds = offer.diamonds > 0 ? $"+{offer.diamonds} diamonds" : "";
            return coins + (coins != "" && diamonds != "" ? "  " : "") + diamonds;
        }

        /// <summary>Whether something free is waiting.</summary>
        public static bool HasGift(PlayerAccount account) => account.Config.offers.Exists(offer => offer.daily && account.IsAvailable(offer));
    }
}
