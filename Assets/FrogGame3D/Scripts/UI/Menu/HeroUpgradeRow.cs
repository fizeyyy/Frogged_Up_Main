using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>One permanent upgrade of the main frog.</summary>
    public class HeroUpgradeRow : MonoBehaviour
    {
        [SerializeField] private Image badge;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text level;
        [SerializeField] private Image levelFill;
        [Tooltip("The value now and after the next level.")]
        [SerializeField] private TMP_Text values;
        [SerializeField] private PriceButton buy;
        [SerializeField] private UIPunch punch;
        [SerializeField] private Color lockedColor = new Color(0.6f, 0.57f, 0.5f);

        private HeroUpgradeData data;

        public HeroUpgradeData Data => data;

        public void Initialize(HeroUpgradeData upgrade, Action<HeroUpgradeRow> clicked)
        {
            data = upgrade;
            icon.sprite = upgrade.icon;
            title.text = upgrade.displayName;
            buy.Initialize(() => clicked(this));
        }

        public void Punch() => punch.Punch();

        public void Refresh(PlayerAccount account)
        {
            int current = account.GetLevel(data);
            bool unlocked = account.IsUnlocked(data), maxed = account.IsMaxed(data);
            badge.color = unlocked ? data.color : lockedColor;
            level.text = $"LV {current}/{data.maximumLevel}";
            levelFill.fillAmount = (float)current / data.maximumLevel;
            string now = data.Format(account.Config.hero, current);
            values.text = maxed ? now : $"{now}  <color=#8E7F63>></color>  <color=#3F8F2B>{data.Format(account.Config.hero, current + 1)}</color>";
            if (maxed) buy.ShowState("MAX");
            else if (!unlocked) buy.ShowState($"<size=75%>PLAYER\nLV {data.requiredLevel}");
            else buy.ShowPrice(account.GetPrice(data), account.Config.coinIcon, account.CanBuy(data));
        }
    }
}
