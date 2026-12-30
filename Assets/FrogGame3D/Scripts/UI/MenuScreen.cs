using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>The first screen: starts the level the player has reached and leads to the upgrades, the shop, and the frogs and abilities.</summary>
    public class MenuScreen : MonoBehaviour
    {
        [SerializeField] private RunConfig config;
        [SerializeField] private ProgressionConfig progression;
        [SerializeField] private MenuStage stage;
        [SerializeField] private AudioManager sounds;
        [SerializeField] private string gameScene = "Pond3D";

        [Header("Main screen")]
        [Tooltip("Everything that disappears while a page is open.")]
        [SerializeField] private GameObject main;
        [SerializeField] private Button play;
        [SerializeField] private TMP_Text level;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button collectionButton;
        [SerializeField] private Button dailyButton;
        [Tooltip("Shown on a button while there is something to buy or claim behind it.")]
        [SerializeField] private GameObject upgradeNotice;
        [SerializeField] private GameObject collectionNotice;
        [SerializeField] private GameObject dailyNotice;
        [Tooltip("Changes the consent for ads. Only shown where the law asks for it.")]
        [SerializeField] private Button privacyButton;

        [Header("Pages")]
        [SerializeField] private AccountBar bar;
        [SerializeField] private HeroUpgradePage upgradePage;
        [SerializeField] private ShopPage shopPage;
        [SerializeField] private CollectionPage collectionPage;
        [SerializeField] private DailyPage dailyPage;
        [SerializeField] private ConfirmDialog dialog;
        [SerializeField] private Toast toast;
        [SerializeField] private SettingsPanel settings;

        [Header("New players")]
        [SerializeField] private MenuGuide guide;

        private MenuPage open;
        private AdService ads;
        private StoreService store;
        private int offeredDay;

        public PlayerAccount Account { get; private set; }

        /// <summary>Null on the main screen.</summary>
        public MenuPage Open => open;
        public CollectionPage CollectionPage => collectionPage;
        public ShopPage ShopPage => shopPage;
        public ConfirmDialog Dialog => dialog;
        public RectTransform PlayPlace => (RectTransform)play.transform;
        public RectTransform CollectionPlace => (RectTransform)collectionButton.transform;
        public RectTransform ShopPlace => (RectTransform)shopButton.transform;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Account = new PlayerAccount(new PondProgress(), progression);
            if (Account.Onboarding == OnboardingStep.FirstBattle)
            {
                // A new player starts in the pond and sees the menu after the first win.
                gameObject.SetActive(false);
                stage.gameObject.SetActive(false);
                SceneManager.LoadScene(gameScene);
                return;
            }
            sounds.Setup();
            UIButtonFeedback.Clicked += VibrateLightly;
            int current = Account.PondLevel;
            EnemyData data = config.GetBoss(current);
            if (Account.OnboardingBattle != null) data = Account.OnboardingBattle.boss;
            level.text = $"{(Account.OnboardingBattle != null ? "WARM-UP" : $"LEVEL {current}")}\n<size=70%>{data.displayName}</size>";
            stage.Initialize(data);
            stage.Outfit.Wear(Account);
            play.onClick.AddListener(() =>
            {
                if (!guide.AllowsPlay) return;
                play.interactable = false;
                Account.FinishOnboarding();
                SceneManager.LoadScene(gameScene);
            });

            ads = AdService.Get(progression.ads);
            // New players are left alone with ads and questions about them.
            if (Account.Onboarding == OnboardingStep.Done) ads.Begin();
            privacyButton.onClick.AddListener(ads.ShowPrivacyOptions);
            privacyButton.gameObject.SetActive(false);

            store = StoreService.Get(progression);
            bar.Initialize(Account);
            dialog.Initialize();
            settings.Initialize();
            settings.CanOpen = () => Account.Onboarding == OnboardingStep.Done && open == null && !dialog.IsOpen;
            var context = new MenuContext { Account = Account, Dialog = dialog, Toast = toast, Bar = bar, Sounds = sounds, Stage = stage, Ads = ads, Store = store };
            Prepare(upgradePage, upgradeButton, context);
            Prepare(shopPage, shopButton, context);
            Prepare(collectionPage, collectionButton, context);
            Prepare(dailyPage, dailyButton, context);
            // New players see the whole menu first.
            dailyButton.gameObject.SetActive(Account.Onboarding == OnboardingStep.Done);
            Account.Changed += ShowNotices;
            ShowNotices();
            guide.Initialize(this);
            store.Delivered += ShowDelivered;
            store.Deferred += ShowDeferred;
            store.Failed += ShowFailed;
            store.Attach(Account);
            OfferDaily();
        }

        private static void VibrateLightly() => Haptics.Play(HapticStrength.Light);

        private void OnDestroy()
        {
            UIButtonFeedback.Clicked -= VibrateLightly;
            if (store == null) return;
            store.Attach(null);
            store.Delivered -= ShowDelivered;
            store.Deferred -= ShowDeferred;
            store.Failed -= ShowFailed;
        }

        private void ShowDelivered(OfferData offer)
        {
            sounds.Play(SoundId.Reward);
            Haptics.Play(HapticStrength.Medium);
            toast.Show(MenuContext.Describe(offer.coins, offer.diamonds), true);
        }

        private void ShowDeferred() => toast.Show("Waiting for approval", true);

        private void ShowFailed(string message)
        {
            sounds.Play(SoundId.Denied);
            toast.Show(message, false);
        }

        private void Prepare(MenuPage page, Button button, MenuContext context)
        {
            page.Initialize(context);
            page.Closed += () => Show(null);
            button.onClick.AddListener(() => Show(page));
        }

        private void Show(MenuPage page)
        {
            if (!guide.Allows(page)) return;
            if (open != null) open.Close();
            open = page;
            main.SetActive(page == null);
            stage.IsClose = page != null && page.ShowsHero;
            if (page == null) return;
            page.Open();
            sounds.Play(SoundId.PageOpen);
        }

        /// <summary>Opens the daily rewards while the one of today is waiting, but only once a day until the menu is loaded again.</summary>
        private void OfferDaily()
        {
            if (open != null || dialog.IsOpen || settings.IsOpen || !play.interactable || offeredDay == Account.Today) return;
            if (Account.Onboarding != OnboardingStep.Done || !Account.HasDailyReward) return;
            offeredDay = Account.Today;
            ShowNotices();
            Show(dailyPage);
        }

        private void ShowNotices()
        {
            dailyNotice.SetActive(Account.HasDailyReward);
            upgradeNotice.SetActive(progression.upgrades.Exists(Account.CanBuy));
            collectionNotice.SetActive(progression.unlocks.Exists(Account.CanBuy));
        }

        private void Update()
        {
            if (privacyButton.gameObject.activeSelf != ads.NeedsPrivacyButton) privacyButton.gameObject.SetActive(ads.NeedsPrivacyButton);
            // A phone can keep the game open until the next day.
            OfferDaily();
            // Escape is also the back button of a phone.
            if (Account.Onboarding != OnboardingStep.Done) return;
            if (!SettingsPanel.BackPressed) return;
            if (settings.IsOpen) settings.Close();
            else if (dialog.IsOpen) dialog.Close();
            else if (open != null) Show(null);
            else if (Application.platform == RuntimePlatform.Android) Application.Quit();
        }
    }
}
