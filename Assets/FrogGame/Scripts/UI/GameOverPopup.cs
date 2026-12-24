using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Shown when the main frog dies. Closing it in any way retries.</summary>
    public class GameOverPopup : PopupWindow
    {
        [Header("Game Over")]
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text penaltyText;

        [Tooltip("Picture of the bug that killed the main frog.")]
        [SerializeField] private Image killerImage;

        public void Show(BugData killer)
        {
            messageText.text = $"The {killer.displayName} ate your main frog!";
            killerImage.sprite = killer.bugSprite;
            killerImage.color = killer.tint;
            penaltyText.text = Context.Giants.Penalty == GameOverPenalty.ResetAllProgress
                ? "Starting a new pond"
                : $"Back to stage {Context.Giants.RetryStage}";
            Open();
        }

        public override void Close()
        {
            if (IsOpen && Context.Giants.IsGameOver)
            {
                if (Context.Giants.Penalty == GameOverPenalty.ResetAllProgress)
                {
                    Time.timeScale = 1;
                    Context.ResetProgress();
                    return;
                }
                Context.Giants.Retry();
            }
            base.Close();
        }
    }
}
