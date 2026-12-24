using TMPro;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Shows what was earned while away. Closing it in any way collects the coins.</summary>
    public class OfflinePopup : PopupWindow
    {
        [Header("Offline Earnings")]
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text amountText;

        public void Show(OfflineReport report)
        {
            string message = report.secondsCounted > 0
                ? $"Your frogs kept snacking for {NumberFormatter.FormatDuration(report.secondsCounted)}!"
                : "You have coins waiting!";
            if (report.secondsAway > report.secondsCounted + 60 && report.secondsCounted > 0) message += "\n(maximum time reached)";
            if (report.frogsLost > 0) message += $"\n{report.frogsLost} frogs grew old while you were away.";
            messageText.text = message;
            amountText.text = "+" + NumberFormatter.Format(report.coins);
            Open();
        }

        public override void Close()
        {
            if (IsOpen) Context.Offline.CollectPending();
            base.Close();
        }
    }
}
