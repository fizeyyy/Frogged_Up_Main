using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Offers a fallen hero a second chance for watching an ad. The battle stands still meanwhile.</summary>
    public class RevivePanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Button watch;
        [SerializeField] private Button giveUp;
        [Tooltip("Seconds to see the hero fall.")]
        [SerializeField, Min(0)] private float delay = 0.9f;

        private RunController run;
        private BossDirector boss;
        private AdService ads;
        private AdConfig config;
        private float age, previousTimeScale = 1;
        private bool watching;

        /// <summary>The battle stands still.</summary>
        public bool IsOpen { get; private set; }

        public void Initialize(RunController runController, BossDirector bossDirector, AdService adService, AdConfig adConfig)
        {
            run = runController;
            boss = bossDirector;
            ads = adService;
            config = adConfig;
            run.Fell += () =>
            {
                age = -delay;
                Animate();
                gameObject.SetActive(true);
            };
            // The boss can still fall to the last shots of the frogs.
            run.Won += Close;
            watch.onClick.AddListener(Watch);
            giveUp.onClick.AddListener(() =>
            {
                if (!IsOpen || watching) return;
                Close();
                run.GiveUp();
            });
            gameObject.SetActive(false);
        }

        private void Watch()
        {
            if (!IsOpen || watching) return;
            watching = true;
            ads.ShowRewarded(earned =>
            {
                watching = false;
                // Whoever closes the ad early can still decide again.
                if (!earned || !IsOpen) return;
                Close();
                run.Revive(config);
            });
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= 0 && !IsOpen)
            {
                IsOpen = true;
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0;
                string name = boss.Boss != null ? boss.Boss.Data.displayName : "The boss";
                text.text = $"{name} has only\n<size=150%><color=#E0452F>{Mathf.CeilToInt(boss.HealthShare * 100)}%</color></size> left!";
                if (boss.HealthShare > 0.5f) text.text = $"Get back up with {config.reviveHealth * 100:0}% health\nand show {name} who owns the pond!";
            }
            watch.interactable = !watching && ads.HasRewarded;
            Animate();
        }

        private void Animate()
        {
            float t = Mathf.Clamp01(age / 0.3f);
            group.alpha = t;
            group.interactable = group.blocksRaycasts = t >= 1;
            window.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, Easing.OutBack(t));
        }

        private void Close()
        {
            if (IsOpen) Time.timeScale = previousTimeScale;
            IsOpen = false;
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (IsOpen) Time.timeScale = previousTimeScale;
        }
    }
}
