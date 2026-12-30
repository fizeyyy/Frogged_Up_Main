using System.Collections.Generic;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Appears a moment after a run is lost or won, shows the result and leads to the next run or the menu.</summary>
    public class RunEndPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text result;

        [Header("Reward")]
        [SerializeField] private TMP_Text coins;
        [SerializeField] private TMP_Text diamonds;
        [SerializeField] private TMP_Text experience;
        [SerializeField] private TMP_Text playerLevel;
        [SerializeField] private Image levelFill;
        [Tooltip("What new player levels paid and opened.")]
        [SerializeField] private TMP_Text news;
        [Tooltip("Player levels the bar fills in a second.")]
        [SerializeField, Min(0.1f)] private float fillSpeed = 0.7f;

        [Header("Buttons")]
        [SerializeField] private Button retry;
        [Tooltip("Shown instead of the retry button after a win, while there is a next level.")]
        [SerializeField] private Button nextLevel;
        [SerializeField] private Button menu;
        [Tooltip("Pays the coins again for watching an ad. The window grows when it is offered.")]
        [SerializeField] private Button doubleCoins;
        [SerializeField, Min(0)] private float doubleCoinsHeight = 172;
        [SerializeField] private string menuScene = "Menu";
        [SerializeField] private Color lostColor = new Color(1f, 0.45f, 0.35f);
        [SerializeField] private Color wonColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField, Min(0)] private float lostDelay = 1.1f;
        [SerializeField, Min(0)] private float wonDelay = 2.2f;

        private RunController run;
        private BossDirector boss;
        private float age, shownProgress;
        private float fullHeight;
        private int shownLevel;
        private PlayerAccount account;
        private AdService ads;
        private bool busy;

        public void Initialize(RunController runController, BossDirector bossDirector, PlayerAccount playerAccount, AdService adService)
        {
            account = playerAccount;
            ads = adService;
            run = runController;
            boss = bossDirector;
            fullHeight = window.sizeDelta.y;
            run.Lost += () => Show(false);
            run.Won += () => Show(true);
            string current = SceneManager.GetActiveScene().path;
            retry.onClick.AddListener(() => Leave(current));
            // The win already saved the next level.
            nextLevel.onClick.AddListener(() => Leave(current));
            menu.onClick.AddListener(() => Leave(menuScene));
            doubleCoins.onClick.AddListener(DoubleCoins);
            gameObject.SetActive(false);
        }

        /// <summary>The only place where an ad may come unasked, and only rarely.</summary>
        private void Leave(string scene)
        {
            if (busy) return;
            busy = true;
            ads.Interrupt(() => SceneManager.LoadScene(scene));
        }

        private void DoubleCoins()
        {
            if (busy) return;
            busy = true;
            ads.ShowRewarded(earned =>
            {
                busy = false;
                if (!earned || !account.DoubleCoins(run.Reward)) return;
                ShowCoins(run.Reward);
                doubleCoins.GetComponentInChildren<TMP_Text>().text = "DOUBLED!";
            });
        }

        private void ShowCoins(RunReward reward) => coins.text = "+" + NumberFormatter.Format(reward.coins * (reward.doubled ? 2 : 1) + reward.levelCoins);

        private void Show(bool won)
        {
            title.text = !won ? run.HasSurrendered ? "RETREAT" : "SQUASHED" : run.Battle != null ? "VICTORY!" : run.IsLastLevel ? "THE POND IS YOURS" : $"LEVEL {run.PondLevel} DONE";
            title.color = won ? wonColor : lostColor;
            string time = RunHud.FormatTime((int)run.Seconds);
            // Rounded up, so a living boss never shows 0%.
            string first = won ? "Boss beaten" : $"{(boss.Boss != null ? boss.Boss.Data.displayName : "The boss")} had {Mathf.CeilToInt(boss.HealthShare * 100)}% left";
            result.text = $"{first}\n{run.Kills} {(run.Kills == 1 ? "bug" : "bugs")} in {time}";
            if (run.Battle == null) ads.EndRun(run.Seconds);
            bool offersCoins = run.Battle == null && run.Reward.coins > 0 && ads.HasRewarded;
            doubleCoins.gameObject.SetActive(offersCoins);
            if (offersCoins) fullHeight += doubleCoinsHeight;
            ShowReward(run.Reward);
            bool hasNext = won && run.Battle == null;
            nextLevel.gameObject.SetActive(hasNext);
            retry.gameObject.SetActive(!hasNext);
            if (won && run.Battle != null) ShowOnlyMenu();
            // Whoever turned a revival down has already seen the hero fall.
            age = won ? -wonDelay : run.GaveUp ? 0 : -lostDelay;
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            gameObject.SetActive(true);
        }

        /// <summary>After an easy battle the way always leads through the menu.</summary>
        private void ShowOnlyMenu()
        {
            retry.gameObject.SetActive(false);
            menu.GetComponentInChildren<TMP_Text>().text = "CONTINUE";
            var place = (RectTransform)menu.transform;
            float saved = ((RectTransform)retry.transform).anchoredPosition.y - place.anchoredPosition.y;
            fullHeight -= saved;
            window.sizeDelta -= new Vector2(0, saved);
        }

        private void ShowReward(RunReward reward)
        {
            ShowCoins(reward);
            diamonds.text = "+" + (reward.diamonds + reward.levelDiamonds);
            diamonds.transform.parent.gameObject.SetActive(reward.diamonds + reward.levelDiamonds > 0);
            experience.text = $"+{reward.experience} XP";
            // Without a new level there is nothing to tell, so the window closes the gap.
            window.sizeDelta = new Vector2(window.sizeDelta.x, fullHeight - (reward.levelAfter > reward.levelBefore ? 0 : news.rectTransform.rect.height));
            shownLevel = reward.levelBefore;
            shownProgress = reward.progressBefore;
            ShowLevel();
            news.text = "";
        }

        /// <summary>Fills the bar level by level, then tells what the new levels brought.</summary>
        private void TickLevel(RunReward reward)
        {
            bool last = shownLevel >= reward.levelAfter;
            float target = last ? reward.progressAfter : 1;
            if (last && shownProgress >= target) return;
            shownProgress = Mathf.MoveTowards(shownProgress, target, fillSpeed * Time.unscaledDeltaTime);
            if (!last && shownProgress >= 1)
            {
                shownProgress = 0;
                shownLevel++;
                news.text = $"New level:  <color=#E08A00>+{reward.levelCoins}</color> coins, <color=#2590D0>+{reward.levelDiamonds}</color> diamonds";
                foreach (UnlockData item in reward.unlocked)
                    if (item.requiredLevel <= shownLevel) news.text += $"\n{item.displayName} can be bought now";
                List<CosmeticData> outfits = reward.outfits.FindAll(item => item.requiredLevel <= shownLevel);
                if (outfits.Count == 1) news.text += $"\n{outfits[0].displayName} is new in the shop";
                else if (outfits.Count > 1) news.text += $"\n{outfits.Count} new outfits in the shop";
            }
            ShowLevel();
        }

        private void ShowLevel()
        {
            playerLevel.text = $"PLAYER LV {shownLevel}";
            levelFill.fillAmount = shownProgress;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age > 0.5f) TickLevel(run.Reward);
            doubleCoins.interactable = !busy && !run.Reward.doubled && ads.HasRewarded;
            float t = Mathf.Clamp01(age / 0.35f);
            group.alpha = t;
            group.interactable = group.blocksRaycasts = t >= 1;
            window.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, Easing.OutBack(t));
        }
    }
}
