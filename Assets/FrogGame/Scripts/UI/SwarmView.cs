using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Shows what the swarm resists and fears, and announces every adaptation.</summary>
    public class SwarmView : MonoBehaviour
    {
        [Header("Always Visible")]
        [SerializeField] private GameObject chip;
        [SerializeField] private Image resistedIcon;
        [SerializeField] private Image weaknessIcon;
        [Tooltip("Fills up until the swarm adapts again.")]
        [SerializeField] private Image timerFill;

        [Header("Announcement")]
        [SerializeField] private CanvasGroup banner;
        [SerializeField] private TMP_Text bannerText;

        private const float BannerSeconds = 3.2f;
        private static readonly string[] ResistNames = { "your SWORD", "TONGUES", "FLUNG FROGS" };
        private static readonly string[] WeakNames = { "Tap them with the SWORD", "Let the TONGUES eat them", "FLING frogs at them" };

        private SwarmManager swarm;
        private UIContext context;
        private float bannerLeft;

        public bool IsAnnouncing => bannerLeft > 0 || (context != null && context.StageBanner.IsShowing);

        public void Initialize(UIContext uiContext)
        {
            context = uiContext;
            swarm = context.Swarm;
            chip.SetActive(false);
            banner.alpha = 0;
            banner.blocksRaycasts = false;
            context.Events.OnSwarmAdapted += Announce;
            context.Events.OnPerkUnlocked += (_, perk) => Show($"<color=#FFD94D>NEW ABILITY: {perk.title}!</color>\n{perk.text}");
        }

        private void Announce(AttackMethod resisted, AttackMethod weakness)
        {
            resistedIcon.sprite = swarm.GetIcon(resisted);
            weaknessIcon.sprite = swarm.GetIcon(weakness);
            string color = ColorUtility.ToHtmlStringRGB(swarm.GetColor(weakness));
            Show($"The swarm learned to block {ResistNames[(int)resisted]}!\n<color=#{color}>{WeakNames[(int)weakness]} for x{swarm.WeakReward:0.#} coins!</color>");
        }

        private void Show(string text)
        {
            bannerText.text = text;
            bannerLeft = BannerSeconds;
        }

        private void Update()
        {
            if (swarm == null) return;
            if (chip.activeSelf != swarm.HasAdapted) chip.SetActive(swarm.HasAdapted);
            timerFill.fillAmount = swarm.Progress;

            // The stage banner goes first. The message waits for it.
            if (context.StageBanner.IsShowing)
            {
                banner.alpha = 0;
                return;
            }
            bannerLeft -= Time.deltaTime;
            banner.alpha = Mathf.MoveTowards(banner.alpha, bannerLeft > 0 ? 1 : 0, Time.unscaledDeltaTime * 5);
            float pop = Mathf.Clamp01((BannerSeconds - bannerLeft) * 4);
            banner.transform.localScale = Vector3.one * (bannerLeft > 0 ? Easing.OutBack(pop) : 1);
        }
    }
}
