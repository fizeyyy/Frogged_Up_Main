#if UNITY_EDITOR
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Stands in for real ads in the Editor: a dark screen that can be watched to the end or closed early.</summary>
    public class EditorAds : IAdNetwork
    {
        private const float Seconds = 3;

        private GameObject screen;
        private Action<bool> shown;
        private float endsAt;

        /// <summary>For trying out what happens without a connection.</summary>
        public static bool Offline { get; set; }

        public bool NeedsPrivacyButton => false;
        public void ShowPrivacyOptions() { }
        public void Begin() { }
        public bool IsReady(AdKind kind) => !Offline && shown == null;

        public void Show(AdKind kind, Action<bool> done)
        {
            shown = done;
            endsAt = Time.realtimeSinceStartup + Seconds;
            screen = new GameObject("Test Ad", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            Add<Image>(screen.transform, Vector2.zero, Vector2.one).color = new Color(0.08f, 0.09f, 0.14f);
            AddText(screen.transform, kind == AdKind.Rewarded ? "TEST AD\nfor a reward" : "TEST AD\nbetween runs", new Vector2(0, 0.4f), new Vector2(1, 0.7f));
            var close = Add<Image>(screen.transform, new Vector2(0.25f, 0.2f), new Vector2(0.75f, 0.28f));
            close.color = new Color(0.4f, 0.42f, 0.5f);
            close.gameObject.AddComponent<Button>().onClick.AddListener(() => Finish(false));
            AddText(close.transform, "CLOSE EARLY", Vector2.zero, Vector2.one).fontSize = 44;
        }

        public void Tick()
        {
            if (shown != null && Time.realtimeSinceStartup >= endsAt) Finish(true);
        }

        private void Finish(bool earned)
        {
            if (shown == null) return;
            UnityEngine.Object.Destroy(screen);
            Action<bool> done = shown;
            shown = null;
            done(earned);
        }

        private static T Add<T>(Transform parent, Vector2 minimum, Vector2 maximum) where T : Graphic
        {
            var item = new GameObject(typeof(T).Name).AddComponent<T>();
            item.transform.SetParent(parent, false);
            RectTransform place = item.rectTransform;
            place.anchorMin = minimum;
            place.anchorMax = maximum;
            place.offsetMin = place.offsetMax = Vector2.zero;
            return item;
        }

        private static TMP_Text AddText(Transform parent, string text, Vector2 minimum, Vector2 maximum)
        {
            var item = Add<TextMeshProUGUI>(parent, minimum, maximum);
            item.text = text;
            item.fontSize = 90;
            item.alignment = TextAlignmentOptions.Center;
            item.raycastTarget = false;
            return item;
        }
    }
}
#endif
