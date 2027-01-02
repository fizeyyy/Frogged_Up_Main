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
        [Tooltip("Shown instead of the price while the player level is too low.")]
        [SerializeField] private Sprite lockIcon;

        private readonly List<ShopTile> tiles = new List<ShopTile>();
        private readonly List<GameDataAsset> items = new List<GameDataAsset>();
        private Tab open;
        private int selected, storeVersion;
        private bool hadAd;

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
            if (tab.isTreasury)
            {
                Context.Store.Refresh();
                items.AddRange(Context.Config.offers.FindAll(offer => (!offer.NeedsAd || Context.Ads.IsSupported) && (!offer.IsPurchase || Context.Store.IsSupported)));
            }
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

        public RectTransform ActionPlace => (RectTransform)action.transform;
        public bool IsSelected(CosmeticData item) => items.Count > 0 && Selected == item;

        /// <summary>Opens the tab of a cosmetic and scrolls to it.</summary>
        public void Reveal(CosmeticData item)
        {
            if (!items.Contains(item)) Show(tabs.Find(tab => !tab.isTreasury && tab.slot == item.slot));
            ScrollTo(list, GetPlace(item));
        }

        /// <summary>The tile of a cosmetic in the open tab.</summary>
        public RectTransform GetPlace(CosmeticData item) => (RectTransform)tiles[items.IndexOf(item)].transform;

        /// <summary>The first tile in the open tab that needs a higher player level, or null.</summary>
        public RectTransform GetFirstLocked()
        {
            int index = items.FindIndex(item => item is CosmeticData cosmetic && !Account.Owns(cosmetic) && !Account.IsUnlocked(cosmetic));
            return index < 0 ? null : (RectTransform)tiles[index].transform;
        }

        private void Select(int index)
        {
            selected = index;
            Refresh();
        }

        protected override void Refresh()
        {
            storeVersion = Context.Store.Version;
            for (int i = 0; i < items.Count; i++)
            {
                tiles[i].SetSelected(i == selected);
                if (items[i] is CosmeticData cosmetic)
                {
                    bool owned = Account.Owns(cosmetic), worn = Account.IsWorn(cosmetic);
                    bool locked = !owned && !Account.IsUnlocked(cosmetic);
                    tiles[i].ShowState(worn ? "EQUIPPED" : owned ? "OWNED" : locked ? $"LV {cosmetic.requiredLevel}" : cosmetic.price.amount.ToString("N0"),
                        owned ? null : locked ? lockIcon : Context.Config.GetIcon(cosmetic.price.currency), worn);
                    tiles[i].SetLocked(locked);
                }
                else if (items[i] is OfferData offer)
                {
                    tiles[i].SetLocked(false);
                    if (offer.NeedsAd) tiles[i].ShowState(Account.IsAvailable(offer) ? $"WATCH AD ({Account.GetAdsLeft(offer)})" : "TOMORROW", null, false);
                    else if (offer.IsPurchase) tiles[i].ShowState(GetStorePrice(offer) ?? "-", null, false);
                    else tiles[i].ShowState(offer.price.amount.ToString("N0"), Context.Config.GetIcon(offer.price.currency), false);
                }
            }

            itemName.text = Selected.displayName;
            itemDescription.text = Selected is CosmeticData wanted && !Account.Owns(wanted) && !Account.IsUnlocked(wanted)
                ? $"Costs {MenuContext.Format(wanted.price)} from player level {wanted.requiredLevel}" : Selected.description;
            if (Selected is CosmeticData chosen)
            {
                TryOn(chosen);
                if (Account.IsWorn(chosen)) action.ShowState("EQUIPPED");
                else if (Account.Owns(chosen)) action.ShowAction("EQUIP");
                else if (!Account.IsUnlocked(chosen)) action.ShowState($"<size=75%>PLAYER\nLV {chosen.requiredLevel}");
                else action.ShowPrice(chosen.price, Context.Config.GetIcon(chosen.price.currency), Account.CanAfford(chosen.price));
            }
            else if (Selected is OfferData offer)
            {
                Context.Stage.Outfit.Wear(Account);
                hadAd = Context.Ads.HasRewarded;
                if (offer.IsPurchase)
                {
                    string price = GetStorePrice(offer);
                    if (Context.Store.IsBuying) action.ShowState("<size=75%>PLEASE\nWAIT");
                    else if (price != null) action.ShowAction(price, true);
                    else action.ShowState("<size=75%>STORE NOT\nREACHED");
                }
                else if (!offer.NeedsAd) action.ShowPrice(offer.price, Context.Config.GetIcon(offer.price.currency), Account.CanAfford(offer.price));
                else if (!Account.IsAvailable(offer)) action.ShowState("TOMORROW");
                else if (hadAd) action.ShowAction("WATCH AD", true);
                else action.ShowState("<size=75%>NO AD\nRIGHT NOW");
            }
        }

        protected override void Update()
        {
            base.Update();
            // Ads and prices load in the background.
            if (storeVersion != Context.Store.Version || Selected is OfferData offer && offer.NeedsAd && hadAd != Context.Ads.HasRewarded) Refresh();
        }

        /// <summary>Null while it cannot be bought.</summary>
        private string GetStorePrice(OfferData offer)
        {
            string price = Context.Store.GetPrice(offer);
            // The font does not have the symbol of every currency.
            return price == null || itemName.font.HasCharacters(price, out uint[] _, true, true) ? price : Context.Store.GetPlainPrice(offer);
        }

        private void TryOn(CosmeticData item)
        {
            CosmeticData Pick(CosmeticSlot slot) => item.slot == slot ? item : Account.GetWorn(slot);
            Context.Stage.Outfit.Wear(Account.Look, Pick(CosmeticSlot.Skin), Pick(CosmeticSlot.Hat), Pick(CosmeticSlot.Cape), Pick(CosmeticSlot.Blade));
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
                if (offer.NeedsAd) Context.Ads.ShowRewarded(earned =>
                {
                    if (earned) Context.Report(Account.ClaimForAd(offer), GetContent(offer), SoundId.Reward);
                });
                // The store asks for itself.
                else if (offer.IsPurchase) Context.Store.Buy(offer);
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

        private static string GetContent(OfferData offer) => MenuContext.Describe(offer.coins, offer.diamonds);
    }
}
