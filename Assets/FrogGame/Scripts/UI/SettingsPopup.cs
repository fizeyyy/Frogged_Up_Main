using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    public class SettingsPopup : PopupWindow
    {
        [Header("Settings")]
        [SerializeField] private Slider soundSlider;
        [SerializeField] private Slider musicSlider;
        [Header("Swipe Switch")]
        [SerializeField] private Toggle swipeToggle;
        [SerializeField] private Image swipeTrack;
        [SerializeField] private RectTransform swipeKnob;
        [SerializeField] private TMP_Text swipeText;
        [SerializeField] private Color onColor = new Color(0.3f, 0.73f, 0.27f);
        [SerializeField] private Color offColor = new Color(0.62f, 0.68f, 0.66f);
        [Header("Reset")]
        [SerializeField] private Button resetButton;
        [SerializeField] private TMP_Text resetText;

        private bool confirmReset;

        protected override void OnInitialize()
        {
            soundSlider.SetValueWithoutNotify(Context.Audio.SoundVolume);
            musicSlider.SetValueWithoutNotify(Context.Audio.MusicVolume);
            soundSlider.onValueChanged.AddListener(value => Context.Audio.SoundVolume = value);
            musicSlider.onValueChanged.AddListener(value => Context.Audio.MusicVolume = value);
            swipeToggle.SetIsOnWithoutNotify(Context.Input.SwipeEnabled);
            ShowSwipe(Context.Input.SwipeEnabled);
            swipeToggle.onValueChanged.AddListener(on =>
            {
                Context.Input.SwipeEnabled = on;
                ShowSwipe(on);
            });
            resetButton.onClick.AddListener(HandleReset);
        }

        private void ShowSwipe(bool on)
        {
            swipeTrack.color = on ? onColor : offColor;
            swipeText.text = on ? "ON" : "OFF";
            // The knob sits at one end and the word fills the other.
            float side = on ? 1 : 0;
            swipeKnob.anchorMin = swipeKnob.anchorMax = swipeKnob.pivot = new Vector2(side, 0.5f);
            swipeKnob.anchoredPosition = new Vector2(on ? -6 : 6, 0);
            swipeText.rectTransform.anchoredPosition = new Vector2(on ? -30 : 24, 0);
        }

        public override void Open()
        {
            confirmReset = false;
            resetText.text = "Reset progress";
            base.Open();
        }

        private void HandleReset()
        {
            if (confirmReset)
            {
                Context.ResetProgress();
                return;
            }
            confirmReset = true;
            resetText.text = "Tap again to erase all";
        }
    }
}
