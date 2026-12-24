using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>The hype meter: how fired up the frogs are, and how fast they attack because of it.</summary>
    public class HypeView : MonoBehaviour
    {
        [SerializeField] private GameObject content;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text label;
        [SerializeField] private UIPunch punch;
        [SerializeField] private Color dozing = new Color(0.45f, 0.55f, 0.75f);
        [SerializeField] private Color normal = new Color(1f, 0.75f, 0.2f);
        [SerializeField] private Color hyped = new Color(1f, 0.35f, 0.15f);

        private UIContext context;
        private int shown = -1;
        private bool wasFull;

        public RectTransform Target => (RectTransform)content.transform;

        public void Initialize(UIContext uiContext)
        {
            context = uiContext;
            content.SetActive(false);
        }

        private void Update()
        {
            if (context == null) return;
            // Without a frog there is nobody to hype up.
            bool show = context.Frogs.LivingFrogs.Count > 0;
            if (content.activeSelf != show) content.SetActive(show);
            if (!show) return;

            float value = context.Hype.Value;
            fill.fillAmount = value;
            fill.color = value < 0.5f ? Color.Lerp(dozing, normal, value * 2) : Color.Lerp(normal, hyped, value * 2 - 1);
            bool full = value >= 1;
            if (full && !wasFull) punch.Punch();
            wasFull = full;

            // Only writes text that changed, because this runs every frame.
            int tenths = Mathf.RoundToInt(context.Hype.FrogSpeed * 10);
            int state = context.Hype.IsDozing ? 0 : tenths;
            if (state == shown) return;
            shown = state;
            label.text = state == 0 ? "FROGS DOZING" : $"HYPE x{tenths / 10f:0.0}";
        }
    }
}
