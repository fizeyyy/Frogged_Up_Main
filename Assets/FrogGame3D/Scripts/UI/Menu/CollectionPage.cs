using System.Collections.Generic;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>All helper frogs and abilities: what they need, what they cost, and which ones come along into the next run.</summary>
    public class CollectionPage : MenuPage
    {
        [Header("Loadout")]
        [SerializeField] private TMP_Text frogCount;
        [SerializeField] private TMP_Text abilityCount;
        [Tooltip("As many as the config has slots.")]
        [SerializeField] private List<LoadoutSlot> frogSlots = new List<LoadoutSlot>();
        [Tooltip("The first one shows the ultimate, the others the ability slots.")]
        [SerializeField] private List<LoadoutSlot> abilitySlots = new List<LoadoutSlot>();

        [Header("Collection")]
        [SerializeField] private UnlockCard cardPrefab;
        [SerializeField] private RectTransform frogList;
        [SerializeField] private RectTransform abilityList;
        [SerializeField] private ScrollRect list;

        private readonly List<UnlockCard> cards = new List<UnlockCard>();

        protected override void OnInitialize()
        {
            foreach (UnlockData item in Context.Config.unlocks)
            {
                UnlockCard card = Instantiate(cardPrefab, item.kind == UnlockKind.Frog ? frogList : abilityList);
                card.Initialize(item, Use, Lead);
                cards.Add(card);
            }
        }

        protected override void OnOpen() => list.verticalNormalizedPosition = 1;
        protected override void OnClose() => Context.Dialog.Close();

        public RectTransform GetPlace(UnlockData item) => (RectTransform)Find(item).transform;
        public RectTransform GetBuyPlace(UnlockData item) => Find(item).BuyPlace;
        /// <summary>Scrolls to a frog or ability.</summary>
        public void Reveal(UnlockData item) => ScrollTo(list, GetPlace(item));
        private UnlockCard Find(UnlockData item) => cards.Find(card => card.Data == item);

        private void Use(UnlockCard card)
        {
            UnlockData item = card.Data;
            if (!Account.Owns(item)) AskToBuy(card);
            else if (Account.IsEquipped(item))
            {
                if (Account.Unequip(item)) Context.Sounds.Play(SoundId.TongueAttack);
            }
            else if (!Account.HasFreeSlot(item.kind)) Context.Refuse(item.kind == UnlockKind.Frog ? "Your squad is full. Remove a frog first." : "No free ability slot. Remove one first.");
            else if (Account.Equip(item))
            {
                Context.Sounds.Play(SoundId.FrogPurchased);
                card.Punch();
            }
        }

        private void AskToBuy(UnlockCard card)
        {
            UnlockData item = card.Data;
            if (!Account.CanBuy(item))
            {
                // Refused with the right reason, without taking anything.
                Context.Report(Account.Buy(item), null, SoundId.Reward);
                return;
            }
            Context.Dialog.Ask(item.displayName, item.icon, Color.white, $"Unlock for {MenuContext.Format(item.price)}?", item.price,
                Context.Config.GetIcon(item.price.currency), () =>
                {
                    if (Context.Report(Account.Buy(item), $"{item.displayName} joined", SoundId.Reward)) card.Punch();
                });
        }

        private void Lead(UnlockCard card)
        {
            if (!Account.MakeLeader(card.Data)) return;
            Context.Sounds.Play(SoundId.FrogPurchased);
            Context.Toast.Show($"{card.Data.displayName} goes first", true);
        }

        protected override void Refresh()
        {
            foreach (UnlockCard card in cards) card.Refresh(Account);
            ShowSlots(frogSlots, 0, UnlockKind.Frog, Context.Config.frogSlots);
            abilitySlots[0].Show(Context.Config.unlocks.Find(item => item.kind == UnlockKind.Ultimate), 0, "ULTIMATE");
            ShowSlots(abilitySlots, 1, UnlockKind.Ability, Context.Config.abilitySlots);
            frogCount.text = $"FROGS {Account.GetEquippedCount(UnlockKind.Frog)}/{Account.GetSlotCount(UnlockKind.Frog)}";
            abilityCount.text = $"ABILITIES {Account.GetEquippedCount(UnlockKind.Ability)}/{Account.GetSlotCount(UnlockKind.Ability)}";
        }

        private void ShowSlots(List<LoadoutSlot> slots, int first, UnlockKind kind, int[] levels)
        {
            for (int i = 0; i < levels.Length && first + i < slots.Count; i++)
            {
                UnlockData item = Account.GetEquipped(kind, i);
                slots[first + i].Show(item, Account.Level < levels[i] ? levels[i] : 0, item == null ? "EMPTY" : kind == UnlockKind.Frog && i == 0 ? "LEADER" : "");
            }
        }
    }
}
