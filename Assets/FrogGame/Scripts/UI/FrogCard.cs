using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>One frog row in the dock.</summary>
    public class FrogCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text dpsText;
        [SerializeField] private TMP_Text ownedText;
        [SerializeField] private TMP_Text abilityText;
        [SerializeField] private Button infoButton;
        [SerializeField] private BuyButton buyButton;
        [SerializeField] private UIPunch punch;

        private UIContext context;
        private FrogData frog;

        public RectTransform BuyTarget => (RectTransform)buyButton.transform;

        public void Setup(UIContext uiContext, FrogData data, Action<FrogData> showInfo)
        {
            context = uiContext;
            frog = data;
            icon.sprite = data.ShopIcon;
            icon.enabled = data.ShopIcon != null;
            nameText.text = data.displayName;
            rarityText.text = data.role;
            rarityText.color = data.roleColor;
            abilityText.text = string.IsNullOrEmpty(data.abilityText) ? data.description : data.abilityText;
            buyButton.SetIcon(context.Economy.OrCoins(data.purchaseCurrency).icon);
            infoButton.onClick.AddListener(() => showInfo(frog));
            buyButton.Button.onClick.AddListener(Buy);
        }

        private void Buy()
        {
            if (!context.Shop.TryBuyFrog(frog)) return;
            punch.Punch();
            Refresh();
        }

        public void Refresh()
        {
            string dps = NumberFormatter.Format(context.Frogs.GetDps(frog));
            int owned = context.Frogs.CountAlive(frog);
            dpsText.text = $"DPS: <color=#FFFFFF>{dps}</color>";
            ownedText.text = owned > 0 ? $"In pond: <color=#6FD0FF>{owned}</color>" : "";

            PurchaseStatus status = context.Shop.GetStatus(frog);
            icon.color = status == PurchaseStatus.Locked ? new Color(0.1f, 0.18f, 0.2f, 0.75f) : Color.white;
            if (status == PurchaseStatus.Locked) buyButton.ShowMessage($"Unlocks at\nstage {frog.unlockStage}");
            else if (status == PurchaseStatus.NoFreeSlot) buyButton.ShowMessage("Pond full");
            else buyButton.ShowPrice(context.Shop.GetCost(frog), $"Buy\n{frog.role}", status == PurchaseStatus.Available);
        }
    }
}
