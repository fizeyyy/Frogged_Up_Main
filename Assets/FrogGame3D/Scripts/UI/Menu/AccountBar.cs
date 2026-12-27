using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Player level, coins and diamonds at the top of every page. Numbers count to their new value.</summary>
    public class AccountBar : MonoBehaviour
    {
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text level;
        [SerializeField] private Image levelFill;
        [SerializeField] private TMP_Text experience;
        [SerializeField] private TMP_Text coins;
        [SerializeField] private TMP_Text diamonds;
        [SerializeField] private UIPunch coinsPunch;
        [SerializeField] private UIPunch diamondsPunch;

        private PlayerAccount account;
        private float shownCoins, shownDiamonds;

        public void Initialize(PlayerAccount playerAccount)
        {
            account = playerAccount;
            shownCoins = account.Coins;
            shownDiamonds = account.Diamonds;
            account.Changed += Refresh;
            Refresh();
            ShowNumbers();
        }

        public void PunchCurrency(Currency currency) => (currency == Currency.Coins ? coinsPunch : diamondsPunch).Punch();

        private void Refresh()
        {
            level.text = $"LV {account.Level}";
            levelFill.fillAmount = account.LevelProgress;
            experience.text = account.IsMaximumLevel ? "MAX" : $"{account.LevelExperience}/{account.LevelNeeded} XP";
            portrait.sprite = account.GetWorn(CosmeticSlot.Skin).icon;
            if (account.Coins != Mathf.RoundToInt(shownCoins)) coinsPunch.Punch();
            if (account.Diamonds != Mathf.RoundToInt(shownDiamonds)) diamondsPunch.Punch();
        }

        private void Update()
        {
            if (Follow(ref shownCoins, account.Coins) | Follow(ref shownDiamonds, account.Diamonds)) ShowNumbers();
        }

        private static bool Follow(ref float shown, int value)
        {
            if (shown == value) return false;
            shown = Mathf.Abs(value - shown) < 1 ? value : Mathf.Lerp(shown, value, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
            return true;
        }

        private void ShowNumbers()
        {
            coins.text = Format(shownCoins);
            diamonds.text = Format(shownDiamonds);
        }

        private static string Format(float value) =>
            value < 100000 ? Mathf.RoundToInt(value).ToString("N0") : NumberFormatter.Format(value);
    }
}
