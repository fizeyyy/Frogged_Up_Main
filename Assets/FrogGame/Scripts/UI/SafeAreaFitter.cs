using UnityEngine;

namespace FrogGame
{
    /// <summary>Keeps its RectTransform inside the screen's safe area (notches, gesture bars).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect applied;
        private Vector2Int screen;

        private void OnEnable() => Apply();

        private void Update()
        {
            if (Screen.safeArea != applied || Screen.width != screen.x || Screen.height != screen.y) Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            applied = Screen.safeArea;
            screen = new Vector2Int(Screen.width, Screen.height);
            var rect = (RectTransform)transform;
            var size = new Vector2(Screen.width, Screen.height);
            rect.anchorMin = applied.min / size;
            rect.anchorMax = applied.max / size;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
