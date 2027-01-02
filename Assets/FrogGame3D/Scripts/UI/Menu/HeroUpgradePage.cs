using System.Collections.Generic;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Sells permanent upgrades of the main frog and shows its rank.</summary>
    public class HeroUpgradePage : MenuPage
    {
        [Header("Rank")]
        [SerializeField] private TMP_Text rank;
        [SerializeField] private TMP_Text rankGoal;
        [SerializeField] private Image rankFill;

        [Header("Upgrades")]
        [SerializeField] private HeroUpgradeRow rowPrefab;
        [SerializeField] private ScrollRect list;

        private readonly List<HeroUpgradeRow> rows = new List<HeroUpgradeRow>();

        protected override void OnInitialize()
        {
            foreach (HeroUpgradeData upgrade in Context.Config.upgrades)
            {
                HeroUpgradeRow row = Instantiate(rowPrefab, list.content);
                row.Initialize(upgrade, Buy);
                rows.Add(row);
            }
            Account.RankedUp += reached =>
            {
                Context.Stage.Outfit.Wear(Account);
                Context.Stage.Celebrate();
                Context.Sounds.Play(SoundId.StageUp);
                Context.Toast.Show($"You're a {reached.title} now. +{reached.diamonds} diamonds", true);
            };
        }

        protected override void OnOpen() => list.verticalNormalizedPosition = 1;

        private void Buy(HeroUpgradeRow row)
        {
            if (Context.Report(Account.Buy(row.Data), null, SoundId.UpgradePurchased)) row.Punch();
        }

        protected override void Refresh()
        {
            foreach (HeroUpgradeRow row in rows) row.Refresh(Account);
            List<HeroRank> ranks = Context.Config.ranks;
            int index = Account.RankIndex, count = Account.UpgradeCount;
            bool last = index == ranks.Count - 1;
            rank.text = ranks[index].title.ToUpperInvariant();
            rankFill.fillAmount = last ? 1 : Mathf.InverseLerp(ranks[index].upgrades, ranks[index + 1].upgrades, count);
            rankGoal.text = last ? "Highest rank" : $"{count}/{ranks[index + 1].upgrades} upgrades to {ranks[index + 1].title}: +{ranks[index + 1].diamonds} diamonds";
        }
    }
}
