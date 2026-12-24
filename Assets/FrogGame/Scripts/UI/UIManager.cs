using UnityEngine;
using UnityEngine.InputSystem;

namespace FrogGame
{
    /// <summary>Starts the UI and decides which window opens.</summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private HudView hud;
        [SerializeField] private StageView stage;
        [SerializeField] private StageBanner stageBanner;
        [SerializeField] private BossBar bossBar;
        [SerializeField] private SwarmView swarm;
        [SerializeField] private PowerBar powerBar;
        [SerializeField] private HypeView hype;
        [SerializeField] private BottomDock dock;
        [SerializeField] private FrogInfoPopup frogInfo;
        [SerializeField] private OfflinePopup offline;
        [SerializeField] private SettingsPopup settings;
        [SerializeField] private RewardPopup rewardPopup;
        [SerializeField] private TutorialView tutorial;
        [SerializeField] private GameOverPopup gameOver;

        private PopupWindow[] windows;

        public void Initialize(UIContext context)
        {
            // Topmost first, for the back button.
            windows = new PopupWindow[] { gameOver, offline, settings, frogInfo };
            foreach (PopupWindow window in windows) window.Initialize(context);
            hud.Initialize(context, settings.Open);
            stage.Initialize(context);
            context.StageBanner = stageBanner;
            stageBanner.Initialize(context);
            bossBar.Initialize(context);
            swarm.Initialize(context);
            powerBar.Initialize(context);
            context.PowerBar = powerBar;
            hype.Initialize(context);
            context.HypeView = hype;
            context.Announcements = swarm;
            dock.Initialize(context);
            rewardPopup.Initialize(context.Events);
            tutorial.Initialize(context, dock);

            context.Events.OnOfflineEarnings += offline.Show;
            context.Events.OnGameOver += killer =>
            {
                // Nothing else may stay open on top of it.
                foreach (PopupWindow window in windows)
                    if (window != gameOver && window.IsOpen) window.Close();
                dock.Close();
                gameOver.Show(killer);
            };
            context.Events.OnFrogTapped += frogInfo.ShowFrog;
            context.Events.OnSlotTapped += slot =>
            {
                if (slot.IsUnlocked) dock.OpenFrogs();
                else dock.OpenUpgrade(StatType.FrogSlots);
            };
        }

        private void Update()
        {
            // Escape is also the Android back button.
            if (windows == null || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            foreach (PopupWindow window in windows)
            {
                if (!window.IsOpen) continue;
                window.Close();
                return;
            }
            if (dock.IsOpen) dock.Close();
        }
    }
}
