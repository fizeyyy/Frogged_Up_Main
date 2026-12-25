using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Appears a moment after a run is lost or won, shows the result and leads to the next run or the menu.</summary>
    public class RunEndPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform window;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text result;
        [SerializeField] private Button retry;
        [Tooltip("Shown instead of the retry button after a win, while there is a next level.")]
        [SerializeField] private Button nextLevel;
        [SerializeField] private Button menu;
        [SerializeField] private string menuScene = "Menu";
        [SerializeField] private Color lostColor = new Color(1f, 0.45f, 0.35f);
        [SerializeField] private Color wonColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField, Min(0)] private float lostDelay = 1.1f;
        [SerializeField, Min(0)] private float wonDelay = 2.2f;

        private RunController run;
        private BossDirector boss;
        private float age;

        public void Initialize(RunController runController, BossDirector bossDirector)
        {
            run = runController;
            boss = bossDirector;
            run.Lost += () => Show(false);
            run.Won += () => Show(true);
            retry.onClick.AddListener(Reload);
            // The win already saved the next level.
            nextLevel.onClick.AddListener(Reload);
            menu.onClick.AddListener(() => SceneManager.LoadScene(menuScene));
            gameObject.SetActive(false);
        }

        private static void Reload() => SceneManager.LoadScene(SceneManager.GetActiveScene().path);

        private void Show(bool won)
        {
            title.text = !won ? "FROG DOWN!" : run.IsLastLevel ? "ALL BOSSES BEATEN!" : $"LEVEL {run.PondLevel} CLEAR!";
            title.color = won ? wonColor : lostColor;
            string time = RunHud.FormatTime((int)run.Seconds);
            // Rounded up, so a living boss never shows 0%.
            string first = won ? $"Boss beaten in {time}" : $"Boss health left: {Mathf.CeilToInt(boss.HealthShare * 100)}%\nYou survived {time}";
            result.text = $"{first}\n{run.Kills} bugs squashed\n{run.Coins} coins";
            bool hasNext = won && !run.IsLastLevel;
            nextLevel.gameObject.SetActive(hasNext);
            retry.gameObject.SetActive(!hasNext);
            age = won ? -wonDelay : -lostDelay;
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(age / 0.35f);
            group.alpha = t;
            group.interactable = group.blocksRaycasts = t >= 1;
            window.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, Easing.OutBack(t));
        }
    }
}
