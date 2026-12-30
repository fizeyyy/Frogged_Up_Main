using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Sound, music and vibration. In a battle it also pauses the game.</summary>
    public class SettingsPanel : MonoBehaviour
    {
        [Serializable]
        private class Switch
        {
            public Button button;
            public Image face;
            public TMP_Text state;
        }

        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform window;
        [SerializeField] private AudioManager sounds;
        [Tooltip("Opens the panel. Lies outside of it.")]
        [SerializeField] private Button open;
        [SerializeField] private Button close;
        [SerializeField] private Switch sound, music, vibration;
        [SerializeField] private Color onColor = Color.green;
        [SerializeField] private Color offColor = Color.gray;

        [Header("Optional")]
        [Tooltip("Ends the battle.")]
        [SerializeField] private Button leave;
        [Tooltip("Hidden while there is no address.")]
        [SerializeField] private Button policy;
        [Tooltip("Both stores ask for one.")]
        [SerializeField] private string policyAddress = "";
        [SerializeField] private TMP_Text version;
        [SerializeField] private bool pausesGame;

        private float age, previousTimeScale = 1;

        public bool IsOpen => gameObject.activeSelf;
        /// <summary>Whether it may open right now. Null = always.</summary>
        public Func<bool> CanOpen { private get; set; }
        public event Action LeftBattle;

        public void Initialize()
        {
            gameObject.SetActive(false);
            open.onClick.AddListener(Open);
            close.onClick.AddListener(Close);
            // These are the volumes of a new game.
            Prepare(sound, () => sounds.SoundVolume > 0, on => sounds.SoundVolume = on ? 0.8f : 0);
            Prepare(music, () => sounds.MusicVolume > 0, on => sounds.MusicVolume = on ? 0.6f : 0);
            Prepare(vibration, () => Haptics.Enabled, on =>
            {
                Haptics.Enabled = on;
                Haptics.Play(HapticStrength.Medium);
            });
            if (leave != null) leave.onClick.AddListener(() =>
            {
                Close();
                LeftBattle?.Invoke();
            });
            if (policy != null)
            {
                policy.gameObject.SetActive(!string.IsNullOrEmpty(policyAddress));
                policy.onClick.AddListener(() => Application.OpenURL(policyAddress));
            }
            if (version != null) version.text = "Version " + Application.version;
        }

        private void Prepare(Switch item, Func<bool> get, Action<bool> set)
        {
            void Refresh()
            {
                item.state.text = get() ? "ON" : "OFF";
                item.face.color = get() ? onColor : offColor;
            }
            item.button.onClick.AddListener(() =>
            {
                set(!get());
                Refresh();
            });
            Refresh();
        }

        /// <summary>Hides the way out, for battles that have to be finished.</summary>
        public void HideLeave()
        {
            if (leave != null) leave.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (IsOpen || CanOpen != null && !CanOpen()) return;
            if (pausesGame)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0;
            }
            age = 0;
            gameObject.SetActive(true);
            Animate();
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (pausesGame) Time.timeScale = previousTimeScale;
            PlayerPrefs.Save();
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (pausesGame && IsOpen) Time.timeScale = previousTimeScale;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            Animate();
        }

        private void Animate()
        {
            float t = Mathf.Clamp01(age / 0.2f);
            group.alpha = t;
            window.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1, Easing.OutBack(t));
        }

        /// <summary>Escape is also the back button of a phone.</summary>
        public static bool BackPressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    }
}
