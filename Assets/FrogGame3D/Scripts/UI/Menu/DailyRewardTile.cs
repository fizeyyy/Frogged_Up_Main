using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>One day in the window of daily rewards. Can be tapped while there is something to collect.</summary>
    public class DailyRewardTile : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image face;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject coins;
        [SerializeField] private TMP_Text coinCount;
        [SerializeField] private GameObject diamonds;
        [SerializeField] private TMP_Text diamondCount;
        [SerializeField] private GameObject check;
        [SerializeField] private Image plate;
        [SerializeField] private TMP_Text label;
        [SerializeField] private UIPunch punch;

        [Header("Colors")]
        [SerializeField] private Color todayColor = new Color(1f, 0.84f, 0.35f);
        [SerializeField] private Color missedColor = new Color(0.72f, 0.9f, 1f);
        [SerializeField] private Color idleColor = new Color(1f, 0.98f, 0.93f);
        [SerializeField] private Color collectColor = new Color(0.71f, 0.88f, 0.29f);
        [SerializeField] private Color adColor = new Color(0.5f, 0.82f, 0.96f);
        [SerializeField] private Color emptyColor = new Color(0.76f, 0.73f, 0.66f);

        public void Initialize(int day, DailyReward reward, Action clicked)
        {
            title.text = $"DAY {day + 1}";
            coins.SetActive(reward.coins > 0);
            coinCount.text = reward.coins.ToString("N0");
            diamonds.SetActive(reward.diamonds > 0);
            diamondCount.text = reward.diamonds.ToString("N0");
            button.onClick.AddListener(() => clicked());
        }

        /// <param name="text">What a tap does, or why it does nothing. Empty = no plate.</param>
        /// <param name="usable">Whether a tap does anything.</param>
        public void Show(DailyState state, string text, bool usable)
        {
            bool taken = state == DailyState.Taken;
            if (taken && !check.activeSelf) punch.Punch();
            check.SetActive(taken);
            content.alpha = taken ? 0.45f : 1;
            face.color = state == DailyState.Today ? todayColor : state == DailyState.Missed ? missedColor : idleColor;
            plate.gameObject.SetActive(!string.IsNullOrEmpty(text));
            plate.color = !usable ? emptyColor : state == DailyState.Today ? collectColor : adColor;
            label.text = text;
            button.interactable = usable;
        }
    }
}
