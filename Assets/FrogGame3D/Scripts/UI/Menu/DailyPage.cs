using System.Collections.Generic;
using FrogGame;
using TMPro;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// The rewards of the week. Opens by itself while the reward of today is waiting. Missed days can still be collected for
    /// watching an ad.
    /// </summary>
    public class DailyPage : MenuPage
    {
        [Header("Daily rewards")]
        [Tooltip("One for every day of the config.")]
        [SerializeField] private List<DailyRewardTile> tiles = new List<DailyRewardTile>();
        [SerializeField] private TMP_Text hint;
        [SerializeField] private PriceButton collect;
        [Tooltip("The window closes this many seconds after everything was collected.")]
        [SerializeField, Min(0)] private float closeDelay = 1.3f;

        private int shownDay;
        private bool hadAd;
        private float closing = float.PositiveInfinity;

        private List<DailyReward> Rewards => Context.Config.dailyRewards;

        protected override void OnInitialize()
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                int day = i;
                tiles[i].gameObject.SetActive(i < Rewards.Count);
                if (i < Rewards.Count) tiles[i].Initialize(i, Rewards[i], () => Take(day));
            }
            collect.Initialize(() => Take(Account.DailyDay));
        }

        protected override void OnOpen() => closing = float.PositiveInfinity;

        private void Take(int day)
        {
            DailyState state = Account.GetDailyState(day);
            if (state == DailyState.Today) Finish(day, false);
            else if (state == DailyState.Missed) Context.Ads.ShowRewarded(earned =>
            {
                if (earned) Finish(day, true);
            });
        }

        private void Finish(int day, bool watchedAd)
        {
            DailyReward reward = Rewards[day];
            if (!Context.Report(Account.TakeDaily(day, watchedAd), MenuContext.Describe(reward.coins, reward.diamonds), SoundId.Reward)) return;
            if (!Account.HasDailyReward && !(Context.Ads.IsSupported && Account.HasMissedDays)) closing = closeDelay;
        }

        protected override void Refresh()
        {
            shownDay = Account.Today;
            hadAd = Context.Ads.HasRewarded;
            for (int i = 0; i < Mathf.Min(tiles.Count, Rewards.Count); i++)
            {
                DailyState state = Account.GetDailyState(i);
                switch (state)
                {
                    case DailyState.Taken:
                        tiles[i].Show(state, "COLLECTED", false);
                        break;
                    case DailyState.Today:
                        tiles[i].Show(state, "COLLECT", true);
                        break;
                    case DailyState.Missed:
                        tiles[i].Show(state, !Context.Ads.IsSupported ? "MISSED" : hadAd ? "WATCH AD" : "NO AD NOW", hadAd);
                        break;
                    default:
                        tiles[i].Show(state, i == Account.DailyDay + 1 ? "TOMORROW" : "", false);
                        break;
                }
            }
            hint.text = Context.Ads.IsSupported && Account.HasMissedDays ? "Missed a day? Watch an ad to collect it!" : "Come back every day for a new reward!";
            if (Account.HasDailyReward) collect.ShowAction("COLLECT", true);
            else collect.ShowState("COME BACK TOMORROW");
        }

        protected override void Update()
        {
            base.Update();
            // Ads load in the background, and a new day can begin while the window is open.
            if (hadAd != Context.Ads.HasRewarded || shownDay != Account.Today) Refresh();
            closing -= Time.unscaledDeltaTime;
            if (closing <= 0) Leave();
        }
    }
}
