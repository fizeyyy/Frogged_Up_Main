using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Fills with every kill and glows when the God Slash is ready. Space does the same as a tap.</summary>
    public class GodSlashButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Image fill;
        [SerializeField] private Image glow;
        [SerializeField] private Color readyColor = Color.white;
        [SerializeField] private Color waitingColor = new Color(0.45f, 0.45f, 0.5f, 0.9f);

        private GodSlash slash;
        private RunController run;

        public void Initialize(GodSlash godSlash, RunController runController)
        {
            slash = godSlash;
            run = runController;
            button.onClick.AddListener(Use);
        }

        private void Use()
        {
            if (!run.IsOver && Time.timeScale > 0) slash.TryUse();
        }

        public void Tick()
        {
            bool ready = slash.IsReady && !run.IsOver;
            fill.fillAmount = slash.Charge;
            icon.color = ready ? readyColor : waitingColor;
            button.interactable = ready;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6);
            glow.enabled = ready;
            if (ready) glow.transform.localScale = Vector3.one * (1.05f + pulse * 0.15f);
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) Use();
        }
    }
}
