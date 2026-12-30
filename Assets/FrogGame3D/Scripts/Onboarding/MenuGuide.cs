using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Leads a new player through the menu. Looks at what is open and what is owned in every frame and points at the next thing to tap,
    /// so it always finds the way back, also after the game was closed. Everything else stays locked until the onboarding is over.
    /// </summary>
    public class MenuGuide : MonoBehaviour
    {
        [SerializeField] private TutorialOverlay overlay;

        private MenuScreen screen;
        private PlayerAccount account;
        private OnboardingConfig config;
        private bool sawUnlock, sawLevels, sawJoined, cameFromUnlock;

        private OnboardingStep Step => account.Onboarding;

        public void Initialize(MenuScreen menu)
        {
            screen = menu;
            account = menu.Account;
            config = account.Config.onboarding;
        }

        /// <summary>Whether the player may start a battle now.</summary>
        public bool AllowsPlay => Step is OnboardingStep.Done or OnboardingStep.SecondBattle or OnboardingStep.FinalBattle;

        /// <param name="page">Null for the main screen.</param>
        public bool Allows(MenuPage page) => page == null || Step switch
        {
            OnboardingStep.Done => true,
            OnboardingStep.BuyUnlock => page == screen.CollectionPage,
            OnboardingStep.Customize => page == screen.ShopPage,
            _ => false
        };

        private void LateUpdate()
        {
            if (account == null) return;
            switch (Step)
            {
                case OnboardingStep.SecondBattle:
                    overlay.Point(screen.PlayPlace, "ROUND TWO", $"The {config.secondBattle.boss.displayName} wants a fight.\nTap Battle!");
                    break;
                case OnboardingStep.BuyUnlock:
                    ShowUnlock();
                    break;
                case OnboardingStep.Customize:
                    ShowShop();
                    break;
                case OnboardingStep.FinalBattle:
                    if (screen.Open != null) overlay.Point(screen.Open.ClosePlace, "LOOKING GOOD!", "Now show it to the bugs.");
                    else overlay.Point(screen.PlayPlace, "YOU'RE READY", "The whole menu is open from now on.\nBut first: Battle!");
                    break;
                default:
                    overlay.Hide();
                    enabled = false;
                    break;
            }
        }

        private void ShowUnlock()
        {
            UnlockData item = config.unlock;
            CollectionPage page = screen.CollectionPage;
            cameFromUnlock = true;
            if (screen.Dialog.IsOpen) overlay.Point(screen.Dialog.ConfirmPlace, "", "Tap the price to buy it");
            else if (screen.Open != page) overlay.Point(screen.CollectionPlace, item.kind == UnlockKind.Frog ? "NEW FROG UNLOCKED" : "NEW ABILITY UNLOCKED", $"You reached player level {item.requiredLevel}.\nTake a look!");
            else if (!sawUnlock)
            {
                page.Reveal(item);
                overlay.Explain(page.GetPlace(item), item.displayName.ToUpperInvariant(),
                    $"Needs player level {item.requiredLevel} - you made it!\nCosts {MenuContext.Format(item.price)}, and you have {account.GetBalance(item.price.currency):N0}.", () => sawUnlock = true);
            }
            else overlay.Point(page.GetBuyPlace(item), "", $"Buy the {item.displayName}");
        }

        private void ShowShop()
        {
            CosmeticData item = config.cosmetic;
            ShopPage page = screen.ShopPage;
            if (screen.Dialog.IsOpen) overlay.Point(screen.Dialog.ConfirmPlace, "", "Tap the price to buy it");
            else if (screen.Open == null) overlay.Point(screen.ShopPlace, "CUSTOMIZE", "Give your frog a new look");
            else if (screen.Open != page)
            {
                if (cameFromUnlock && !sawJoined) overlay.Explain(screen.CollectionPage.GetPlace(config.unlock), $"{config.unlock.displayName.ToUpperInvariant()} IS YOURS",
                    "Equipped frogs and abilities show up as power-ups in battle.", () => sawJoined = true);
                else overlay.Point(screen.Open.ClosePlace, "", "Back to the pond");
            }
            else if (!sawLevels)
            {
                page.Reveal(item);
                RectTransform locked = page.GetFirstLocked();
                if (locked == null) sawLevels = true;
                else overlay.Explain(locked, "MORE TO UNLOCK", "Skins, hats, capes and blades open up as your player level rises.", () => sawLevels = true);
            }
            else if (!page.IsSelected(item))
            {
                page.Reveal(item);
                overlay.Point(page.GetPlace(item), item.displayName.ToUpperInvariant(), $"New at player level {item.requiredLevel}.\nTap to try it on!");
            }
            else overlay.Point(page.ActionPlace, "SUITS YOU", $"Buy it for {MenuContext.Format(item.price)}");
        }
    }
}
