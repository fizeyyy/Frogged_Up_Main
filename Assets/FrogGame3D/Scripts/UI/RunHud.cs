using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Time, kills, experience, and the health bar that follows the hero.</summary>
    public class RunHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text time;
        [SerializeField] private TMP_Text kills;
        [SerializeField] private TMP_Text coins;

        [Header("Experience")]
        [SerializeField] private Image experienceFill;
        [SerializeField] private TMP_Text level;
        [SerializeField] private Image portrait;

        [Header("Health")]
        [SerializeField] private RectTransform healthBar;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image healthTrail;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private Gradient healthColors;
        [Tooltip("Place of the bar compared with the hero's feet.")]
        [SerializeField] private Vector3 healthOffset = new Vector3(0, 2.3f, 0);

        private RunController run;
        private PlayerHealth health;
        private ExperienceSystem experience;
        private Camera view;
        private int shownSeconds = -1, shownKills = -1, shownCoins = -1, shownLevel = -1, shownHealth = -1;

        /// <summary>Moves the health bar up, above what the main frog wears.</summary>
        public float HatHeight { get; set; }

        public void Initialize(RunController runController, PlayerHealth playerHealth, ExperienceSystem experienceSystem, Camera worldCamera, Sprite heroPortrait)
        {
            portrait.sprite = heroPortrait;
            run = runController;
            health = playerHealth;
            view = worldCamera;
            experience = experienceSystem;
            experienceFill.fillAmount = 0;
            healthTrail.fillAmount = 1;
        }

        /// <summary>Runs after the camera has moved.</summary>
        public void Tick(float deltaTime)
        {
            // Texts are only rebuilt when they change.
            int seconds = (int)run.Seconds;
            if (seconds != shownSeconds)
            {
                shownSeconds = seconds;
                time.text = FormatTime(seconds);
            }
            if (run.Kills != shownKills)
            {
                shownKills = run.Kills;
                kills.text = shownKills.ToString();
            }

            if (run.Coins != shownCoins)
            {
                shownCoins = run.Coins;
                coins.text = shownCoins.ToString();
            }

            if (experience.Level != shownLevel)
            {
                shownLevel = experience.Level;
                level.text = $"LV {shownLevel}";
                experienceFill.fillAmount = 0;
            }
            float progress = (float)experience.Current / experience.Needed;
            experienceFill.fillAmount = Mathf.Lerp(experienceFill.fillAmount, progress, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));

            float share = health.Current / health.Maximum;
            healthFill.fillAmount = share;
            int points = Mathf.CeilToInt(health.Current);
            if (points != shownHealth)
            {
                shownHealth = points;
                healthText.text = points.ToString();
            }
            healthFill.color = healthColors.Evaluate(share);
            healthTrail.fillAmount = Mathf.Max(share, Mathf.MoveTowards(healthTrail.fillAmount, share, deltaTime * 0.5f));
            healthBar.position = view.WorldToScreenPoint(health.transform.position + healthOffset + Vector3.up * HatHeight);
            if (healthBar.gameObject.activeSelf != health.IsAlive) healthBar.gameObject.SetActive(health.IsAlive);
        }

        public static string FormatTime(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }
}
