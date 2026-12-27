using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
        [Tooltip("Shown on a button while there is something to buy or claim behind it.")]
        [SerializeField] private GameObject upgradeNotice;
        [SerializeField] private GameObject shopNotice;
        [SerializeField] private GameObject collectionNotice;

        [Header("Pages")]
        [SerializeField] private AccountBar bar;
        [SerializeField] private HeroUpgradePage upgradePage;
        [SerializeField] private ShopPage shopPage;
        [SerializeField] private CollectionPage collectionPage;
        [SerializeField] private ConfirmDialog dialog;
        [SerializeField] private Toast toast;

        private MenuPage open;

        public PlayerAccount Account { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            sounds.Setup();
            Account = new PlayerAccount(new PondProgress(), progression);
            int current = Account.GetPondLevel(config.LevelCount);
            EnemyData data = config.bosses[current - 1];
            level.text = $"LEVEL {current}\n<size=70%>{data.displayName}</size>";
            stage.Initialize(data);
            stage.Outfit.Wear(Account);
            play.onClick.AddListener(() =>
            {
                play.interactable = false;
                SceneManager.LoadScene(gameScene);
            });

            bar.Initialize(Account);
            dialog.Initialize();
            var context = new MenuContext { Account = Account, Dialog = dialog, Toast = toast, Bar = bar, Sounds = sounds, Stage = stage };
            Prepare(upgradePage, upgradeButton, context);
            Prepare(shopPage, shopButton, context);
            Prepare(collectionPage, collectionButton, context);
            Account.Changed += ShowNotices;
            ShowNotices();
        }

        private void Prepare(MenuPage page, Button button, MenuContext context)
        {
            page.Initialize(context);
            page.Closed += () => Show(null);
            button.onClick.AddListener(() => Show(page));
        }

        private void Show(MenuPage page)
        {
            if (open != null) open.Close();
            open = page;
            main.SetActive(page == null);
            stage.IsClose = page != null && page.ShowsHero;
            if (page != null) page.Open();
        }

        private void ShowNotices()
        {
            upgradeNotice.SetActive(progression.upgrades.Exists(Account.CanBuy));
            shopNotice.SetActive(ShopPage.HasGift(Account));
            collectionNotice.SetActive(progression.unlocks.Exists(Account.CanBuy));
        }

        private void Update()
        {
            // Escape is also the back button of a phone.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (dialog.IsOpen) dialog.Close();
            else if (open != null) Show(null);
        }
    }
}
