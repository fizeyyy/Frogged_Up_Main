using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>A short message that disappears by itself.</summary>
    public class Toast : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image plate;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color goodColor = new Color(0.31f, 0.72f, 0.4f);
        [SerializeField] private Color badColor = new Color(0.85f, 0.27f, 0.25f);
        [SerializeField, Min(0.5f)] private float seconds = 2f;

        private float age = float.MaxValue;

        public string Message => label.text;

        public void Show(string message, bool good)
        {
            label.text = message;
            plate.color = good ? goodColor : badColor;
            age = 0;
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01((seconds - age) / 0.3f);
            plate.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1, Easing.OutBack(Mathf.Clamp01(age / 0.25f)));
        }
    }
}
