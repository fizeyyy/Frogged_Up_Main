using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>One upgrade row in the dock.</summary>
    public class UpgradeCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private BuyButton buyButton;
        [SerializeField] private UIPunch punch;

        private UIContext context;
        private UpgradeData upgrade;
        private BottomDock dock;

        public RectTransform BuyTarget => (RectTransform)buyButton.transform;

        public void Setup(UIContext uiContext, UpgradeData data, BottomDock owner)
        {
            context = uiContext;
            upgrade = data;
            dock = owner;
            icon.sprite = data.icon;
            icon.enabled = data.icon != null;
            nameText.text = data.displayName;
            descriptionText.text = data.description;
            buyButton.SetIcon(context.Economy.OrCoins(data.costCurrency).icon);
            buyButton.Button.onClick.AddListener(Buy);
        }

        private void Buy()
        {
            if (!context.Upgrades.TryPurchase(upgrade, context.Upgrades.GetBulkLevels(upgrade, dock.BuyAmount))) return;
            punch.Punch();
            dock.Refresh();
        }

        public void Refresh()
        {
            UpgradeManager upgrades = context.Upgrades;
            int level = upgrades.GetLevel(upgrade);
            levelText.text = $"Lv. <color=#6FD0FF>{level}</color>" + (upgrade.maximumLevel > 0 ? $" / {upgrade.maximumLevel}" : "");
            effectText.text = upgrade.FormatEffect(level);
            UpgradeMilestone next = upgrade.GetNextMilestone(level);
            descriptionText.text = next == null ? upgrade.description
                : $"<color=#FFD94D>Lv. {next.level} {next.title}:</color> {next.text}";

            bool unlocked = upgrades.IsUnlocked(upgrade);
            icon.color = unlocked ? Color.white : new Color(0.1f, 0.18f, 0.2f, 0.75f);
            if (!unlocked)
            {
                buyButton.ShowMessage($"Unlocks at\nstage {upgrade.unlockStage}");
                return;
            }
            if (upgrades.IsMaxed(upgrade))
            {
                buyButton.ShowMessage("MAX");
                return;
            }
            int levels = upgrades.GetBulkLevels(upgrade, dock.BuyAmount);
            double cost = upgrades.GetCost(upgrade, levels);
            string label = levels > 1 ? $"Level Up x{levels}" : "Level Up";
            buyButton.ShowPrice(cost, $"{label}\n{upgrade.FormatGain(level, levels)}",
                context.Economy.CanAfford(upgrade.costCurrency, cost));
        }
    }
}
