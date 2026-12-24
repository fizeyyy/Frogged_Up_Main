using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>
    /// Banner for special rewards. It queues, closes by itself and never blocks play;
    /// tapping it skips to the next one.
    /// </summary>
    public class RewardPopup : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private float duration = 1.8f;
        [Tooltip("Older rewards are dropped from the queue beyond this.")]
        [SerializeField] private int maximumQueue = 4;

        private readonly Queue<RewardResult> queue = new Queue<RewardResult>();
        private float time;
        private bool showing;

        public void Initialize(GameEvents events)
        {
            button.onClick.AddListener(() => time = Mathf.Max(time, duration - 0.2f));
            events.OnRewardReceived += result =>
            {
                if (result.reward == null || !result.reward.showPopup) return;
                queue.Enqueue(result);
                while (queue.Count > maximumQueue) queue.Dequeue();
            };
            SetVisible(false);
        }

        private void Update()
        {
            if (!showing)
            {
                if (queue.Count > 0) Show(queue.Dequeue());
                return;
            }

            time += Time.unscaledDeltaTime;
            panel.localScale = Vector3.one * Easing.OutBack(Mathf.Clamp01(time / 0.3f));
            group.alpha = Mathf.Clamp01((duration - time) / 0.2f);
            if (time >= duration) SetVisible(false);
        }

        private void Show(RewardResult result)
        {
            RewardData reward = result.reward;
            icon.sprite = reward.DisplayIcon;
            icon.enabled = icon.sprite != null;
            titleText.text = reward.displayName;
            amountText.text = reward.kind == RewardKind.TemporaryCoinMultiplier
                ? $"Coins x{NumberFormatter.Format(reward.coinMultiplier)} for {NumberFormatter.FormatDuration(result.amount)}"
                : "+" + NumberFormatter.Format(result.amount);
            time = 0;
            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            showing = visible;
            panel.localScale = Vector3.zero;
            group.alpha = visible ? 1 : 0;
            group.blocksRaycasts = visible;
        }
    }
}
