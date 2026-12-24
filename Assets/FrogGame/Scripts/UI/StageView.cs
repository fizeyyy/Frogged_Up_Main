using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Previous, current and next stage, with a ring that fills towards the next one.</summary>
    public class StageView : MonoBehaviour
    {
        [SerializeField] private GameObject previous;
        [SerializeField] private TMP_Text previousText;
        [SerializeField] private TMP_Text currentText;
        [SerializeField] private TMP_Text nextText;
        [SerializeField] private Image progressRing;
        [SerializeField] private UIPunch punch;
        [Header("Movement")]
        [SerializeField] private RectTransform current;
        [SerializeField] private RectTransform next;
        [Tooltip("The ring changes colour and beats once a second for this long before the next stage.")]
        [SerializeField, Min(0)] private float countdownSeconds = 5f;
        [SerializeField] private Color countdownColor = new Color(1f, 0.45f, 0.2f);

        private const float SlideSeconds = 0.6f;

        private ProgressionManager progression;
        private int shown = -1, lastSecond;
        private float spacing, slide = 1, direction;
        private Color ringColor;

        public void Initialize(UIContext context)
        {
            progression = context.Progression;
            spacing = next.anchoredPosition.x;
            ringColor = progressRing.color;
        }

        private void Update()
        {
            if (progression == null) return;
            progressRing.fillAmount = progression.StageProgress;
            CountDown();
            int stage = progression.Stage;
            if (slide < 1) Slide();
            if (stage == shown) return;
            if (shown >= 0)
            {
                direction = stage > shown ? 1 : -1;
                slide = 0;
                Slide();
            }
            shown = stage;
            previous.SetActive(stage > 1);
            previousText.text = (stage - 1).ToString();
            currentText.text = stage.ToString();
            nextText.text = (stage + 1).ToString();
        }

        private void CountDown()
        {
            float left = progression.SecondsToNextStage;
            bool close = left <= countdownSeconds;
            progressRing.color = close ? countdownColor : ringColor;
            int second = close ? Mathf.CeilToInt(left) : 0;
            if (second != lastSecond && second > 0) punch.Punch();
            lastSecond = second;
        }

        /// <summary>Every number moves one place along, so the next stage visibly becomes the current one.</summary>
        private void Slide()
        {
            slide = Mathf.Clamp01(slide + Time.unscaledDeltaTime / SlideSeconds);
            float eased = Easing.OutBack(slide);
            Vector2 offset = new Vector2((1 - eased) * spacing * direction, 0);
            current.anchoredPosition = offset;
            next.anchoredPosition = new Vector2(spacing, 0) + offset;
            ((RectTransform)previous.transform).anchoredPosition = new Vector2(-spacing, 0) + offset;
            next.localScale = previous.transform.localScale = Vector3.one * Mathf.Max(0, eased);
        }
    }
}
