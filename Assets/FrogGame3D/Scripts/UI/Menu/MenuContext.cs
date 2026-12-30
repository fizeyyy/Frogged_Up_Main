using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>What the pages of the menu work with.</summary>
    public class MenuContext
    {
        public PlayerAccount Account { get; set; }
        public ConfirmDialog Dialog { get; set; }
        public Toast Toast { get; set; }
        public AccountBar Bar { get; set; }
        public AudioManager Sounds { get; set; }
        public MenuStage Stage { get; set; }
        public AdService Ads { get; set; }
        public StoreService Store { get; set; }

        public ProgressionConfig Config => Account.Config;

        /// <summary>Tells the player how a purchase went. Returns whether it worked.</summary>
        /// <param name="success">Shown when it worked.</param>
        public bool Report(PurchaseResult result, string success, SoundId sound)
        {
            switch (result)
            {
                case PurchaseResult.Done:
                    Sounds.Play(sound);
                    if (!string.IsNullOrEmpty(success)) Toast.Show(success, true);
                    return true;
                case PurchaseResult.NotEnoughCoins:
                    Refuse("Not enough coins");
                    Bar.PunchCurrency(Currency.Coins);
                    return false;
                case PurchaseResult.NotEnoughDiamonds:
                    Refuse("Not enough diamonds. Bosses drop them.");
                    Bar.PunchCurrency(Currency.Diamonds);
                    return false;
                case PurchaseResult.Locked:
                    Refuse("Your player level is too low.");
                    return false;
                case PurchaseResult.AlreadyOwned:
                    Refuse("You already own this.");
                    return false;
                default:
                    Refuse("Come back tomorrow");
                    return false;
            }
        }

        public void Refuse(string message)
        {
            Sounds.Play(SoundId.Denied);
            Toast.Show(message, false);
        }

        /// <summary>What the player just got.</summary>
        public static string Describe(int coins, int diamonds)
        {
            string first = coins > 0 ? $"+{coins:N0} coins" : "", second = diamonds > 0 ? $"+{diamonds:N0} diamonds" : "";
            return first + (first != "" && second != "" ? "  " : "") + second;
        }

        public static string Format(Price price) => $"{price.amount:N0} {(price.currency == Currency.Coins ? "coins" : "diamonds")}";
    }
}
