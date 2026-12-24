using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Always-visible counters and the settings button.</summary>
    public class HudView : MonoBehaviour
    {
        [Header("Coins")]
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private TMP_Text incomeText;
        [SerializeField] private UIPunch coinPunch;
        [SerializeField] private CoinFlyers coinFlyers;

        [Header("Counters")]
        [SerializeField] private TMP_Text bugsEatenText;
        [SerializeField] private Transform counterRoot;
        [SerializeField] private CurrencyCounter counterPrefab;
        [SerializeField] private GameObject buffPanel;
        [SerializeField] private TMP_Text buffText;

        [Header("Buttons")]
        [SerializeField] private Button settingsButton;

        private readonly Dictionary<CurrencyData, CurrencyCounter> counters = new Dictionary<CurrencyData, CurrencyCounter>();
        private UIContext context;
        private double shownCoins, targetCoins;
        private float slowTimer;

        public void Initialize(UIContext uiContext, Action openSettings)
        {
            context = uiContext;
            coinFlyers.Initialize(context.Events, context.Pond, context.Economy.CoinCurrency);
            coinFlyers.Arrived += coinPunch.Punch;

            settingsButton.onClick.AddListener(() => openSettings());

            foreach (CurrencyData currency in context.Database.currencies)
            {
                if (currency == null || !currency.showInHud || currency == context.Economy.CoinCurrency) continue;
                CurrencyCounter counter = Instantiate(counterPrefab, counterRoot);
                counter.Setup(currency, context.Economy.GetBalance(currency));
                counters.Add(currency, counter);
            }

            context.Events.OnCoinsChanged += (total, _) => targetCoins = total;
            context.Events.OnCurrencyChanged += (currency, total) =>
            {
                if (counters.TryGetValue(currency, out CurrencyCounter counter)) counter.SetAmount(total);
            };
            context.Events.OnIncomeChanged += ShowIncome;
            context.Events.OnBugKilled += _ => ShowBugs();

            shownCoins = targetCoins = context.Economy.Coins;
            coinText.text = NumberFormatter.Format(shownCoins);
            ShowIncome(0);
            ShowBugs();
            RefreshSlow();
        }

        private void ShowIncome(double perSecond) => incomeText.text = NumberFormatter.Format(perSecond) + " / sec";
        private void ShowBugs() => bugsEatenText.text = NumberFormatter.Format(context.Progression.TotalBugsEaten);

        private void Update()
        {
            if (context == null) return;
            if (shownCoins != targetCoins)
            {
                // Roll towards the new total, then snap once the difference is invisible.
                shownCoins += (targetCoins - shownCoins) * (1 - Math.Exp(-12 * Time.unscaledDeltaTime));
                if (Math.Abs(targetCoins - shownCoins) < Math.Max(0.05, targetCoins * 0.0005)) shownCoins = targetCoins;
                coinText.text = NumberFormatter.Format(shownCoins);
            }

            slowTimer -= Time.unscaledDeltaTime;
            if (slowTimer <= 0) RefreshSlow();
        }

        /// <summary>Things that do not need to be checked every frame.</summary>
        private void RefreshSlow()
        {
            slowTimer = 0.25f;

            float longest = 0;
            foreach (RewardManager.ActiveBuff buff in context.Rewards.Buffs) longest = Mathf.Max(longest, buff.secondsLeft);
            buffPanel.SetActive(longest > 0);
            if (longest > 0)
                buffText.text = $"Coins x{NumberFormatter.Format(context.Rewards.BuffMultiplier)}  {NumberFormatter.FormatDuration(Math.Ceiling(longest))}";
        }
    }
}
