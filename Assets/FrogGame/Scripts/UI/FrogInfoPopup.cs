using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Details of a frog type from the shop, or of one frog in the pond.</summary>
    public class FrogInfoPopup : PopupWindow
    {
        [Header("Frog Information")]
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image rarityBadge;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text statNamesText;
        [SerializeField] private TMP_Text statValuesText;
        [SerializeField] private TMP_Text abilityText;
        [SerializeField] private GameObject lifeRoot;
        [SerializeField] private Image lifeFill;
        [SerializeField] private TMP_Text lifeText;
        [SerializeField] private Button releaseButton;
        [SerializeField] private TMP_Text releaseText;

        private readonly StringBuilder names = new StringBuilder();
        private readonly StringBuilder values = new StringBuilder();
        private FrogController frog;
        private float timer;

        protected override void OnInitialize()
        {
            releaseButton.onClick.AddListener(() =>
            {
                Context.Shop.ReleaseFrog(frog);
                Close();
            });
            Context.Events.OnFrogDied += dead => { if (dead == frog && IsOpen) Close(); };
        }

        public void ShowType(FrogData data)
        {
            frog = null;
            ShowBasics(data);
            WriteStats(data);
            Open();
        }

        public void ShowFrog(FrogController target)
        {
            frog = target;
            ShowBasics(target.Data);
            Refresh();
            Open();
        }

        private void ShowBasics(FrogData data)
        {
            icon.sprite = data.ShopIcon;
            icon.enabled = data.ShopIcon != null;
            nameText.text = data.displayName;
            rarityText.text = data.rarity.ToString();
            rarityBadge.color = data.rarity.ToColor();
            descriptionText.text = data.description;
            abilityText.text = string.IsNullOrEmpty(data.abilityText) ? "No special ability" : data.abilityText;
            lifeRoot.SetActive(frog != null);
            releaseButton.gameObject.SetActive(frog != null);
        }

        private void Update()
        {
            if (frog == null || !IsOpen) return;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0) Refresh();
        }

        private void Refresh()
        {
            timer = 0.25f;
            WriteStats(frog.Data);
            lifeFill.fillAmount = frog.LifeFraction;
            lifeText.text = NumberFormatter.FormatDuration(frog.RemainingLifespan) + " left";
            releaseText.text = "Release  +" + NumberFormatter.Format(Context.Shop.GetReleaseRefund(frog));
        }

        private void WriteStats(FrogData data)
        {
            names.Clear();
            values.Clear();
            UpgradeManager upgrades = Context.Upgrades;
            Line("Rage", NumberFormatter.Format(upgrades.GetStat(StatType.FrogDamage, data.baseDamage)));
            Line("Fire rate", (data.attackInterval / upgrades.GetStat(StatType.FrogAttackSpeed, 1)).ToString("0.##") + "s");
            Line("Range", upgrades.GetStat(StatType.FrogRange, data.attackRange).ToString("0.#"));
            Line("Lifespan", NumberFormatter.FormatDuration(upgrades.GetStat(StatType.FrogLifespan, data.maximumLifespan)));
            Line("Coin bonus", "x" + NumberFormatter.Format(data.coinRewardMultiplier));
            Line("Targets", TargetName(data.targeting));
            if (frog != null)
            {
                Line("Bugs eaten", NumberFormatter.Format(frog.BugsEaten));
                Line("Coins earned", NumberFormatter.Format(frog.CoinsEarned));
            }
            statNamesText.text = names.ToString();
            statValuesText.text = values.ToString();
        }

        private void Line(string label, string value)
        {
            names.AppendLine(label);
            values.AppendLine(value);
        }

        private static string TargetName(TargetingStrategy strategy)
        {
            switch (strategy)
            {
                case TargetingStrategy.LowestHealth: return "Weakest";
                case TargetingStrategy.HighestReward: return "Most valuable";
                case TargetingStrategy.ClosestToBottom: return "Lowest";
                default: return "Closest";
            }
        }
    }
}
