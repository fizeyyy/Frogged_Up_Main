using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>One helper frog or ability with everything that can be done with it.</summary>
    public class UnlockCard : MonoBehaviour
    {
        [SerializeField] private Image face;
        [SerializeField] private Image band;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject lockSign;
        [Tooltip("Behind portraits. Symbols lie directly on the colour.")]
        [SerializeField] private GameObject paper;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [Tooltip("Shows how close the player is to the required level.")]
        [SerializeField] private GameObject requirement;
        [SerializeField] private Image requirementFill;
        [SerializeField] private TMP_Text requirementText;
        [Tooltip("What buying will cost, while it is still locked.")]
        [SerializeField] private Image lockedPriceIcon;
        [SerializeField] private TMP_Text lockedPrice;
        [SerializeField] private PriceButton main;
        [Tooltip("Makes a frog the leader.")]
        [SerializeField] private PriceButton second;
        [SerializeField] private UIPunch punch;
        [SerializeField] private Color lockedColor = new Color(0.55f, 0.52f, 0.46f);
        [SerializeField] private Color lockedIconColor = new Color(0.16f, 0.14f, 0.13f, 0.75f);
        [SerializeField] private Color equippedFaceColor = new Color(0.87f, 1f, 0.8f);

        public UnlockData Data { get; private set; }
        public RectTransform BuyPlace => (RectTransform)main.transform;

        public void Initialize(UnlockData item, Action<UnlockCard> clicked, Action<UnlockCard> leadClicked)
        {
            Data = item;
            icon.sprite = item.icon;
            paper.SetActive(item.kind == UnlockKind.Frog);
            title.text = item.displayName;
            description.text = item.description;
            main.Initialize(() => clicked(this));
            second.Initialize(() => leadClicked(this));
        }

        public void Punch() => punch.Punch();

        public void Refresh(PlayerAccount account)
        {
            bool owned = account.Owns(Data), unlocked = account.IsUnlocked(Data), equipped = account.IsEquipped(Data);
            face.color = equipped ? equippedFaceColor : Color.white;
            band.color = unlocked ? Data.color : lockedColor;
            icon.color = unlocked ? Color.white : lockedIconColor;
            lockSign.SetActive(!unlocked);
            requirement.SetActive(!unlocked);
            description.gameObject.SetActive(true);
            if (!unlocked)
            {
                requirementFill.fillAmount = (float)account.Level / Data.requiredLevel;
                requirementText.text = $"PLAYER LV {account.Level}/{Data.requiredLevel}";
                lockedPriceIcon.sprite = account.Config.GetIcon(Data.price.currency);
                lockedPrice.text = Data.price.amount.ToString("N0");
            }

            bool leads = equipped && Data.kind == UnlockKind.Frog;
            second.gameObject.SetActive(leads);
            if (leads && account.Leader == Data) second.ShowState("LEADER");
            else if (leads) second.ShowAction("LEAD");

            main.gameObject.SetActive(unlocked);
            if (!owned) main.ShowPrice(Data.price, account.Config.GetIcon(Data.price.currency), account.CanBuy(Data));
            else if (Data.kind == UnlockKind.Ultimate) main.ShowState("ALWAYS ON");
            else if (!equipped) main.ShowAction("EQUIP", true);
            else if (account.CanUnequip(Data)) main.ShowAction("REMOVE");
            else main.ShowState("EQUIPPED");
        }
    }
}
