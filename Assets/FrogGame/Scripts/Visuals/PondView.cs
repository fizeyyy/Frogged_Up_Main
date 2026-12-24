using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Fits the camera and background to any screen and reports the playable area.</summary>
    public class PondView : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private SpriteRenderer background;
        [Tooltip("Width in world units that always fits on screen.")]
        [SerializeField] private float playWidth = 10f;
        [Tooltip("Height that always fits, which matters on tablets and PC windows.")]
        [SerializeField] private float minimumHeight = 16.5f;

        private Vector2Int lastScreen;
        private Rect lastSafeArea;
        private float shake, bottomInset, restingInset;

        /// <summary>The visible pond above the dock, limited to the play width.</summary>
        public Rect PlayArea { get; private set; }
        /// <summary>Visible height compared with the height while the dock is closed.</summary>
        public float VerticalScale { get; private set; } = 1;
        /// <summary>Width of the whole screen in world units, which can exceed the play width.</summary>
        public float VisibleWidth => viewCamera.orthographicSize * 2 * viewCamera.aspect;
        public event Action LayoutChanged;

        public void Initialize() => ApplyLayout();

        public Vector3 ScreenToWorld(Vector2 screen)
        {
            Vector3 world = viewCamera.ScreenToWorldPoint(screen);
            world.z = 0;
            return world;
        }

        public Vector2 WorldToScreen(Vector3 world) => viewCamera.WorldToScreenPoint(world);

        /// <summary>Screen pixels above the safe area's bottom that the dock covers, now and while closed.</summary>
        public void SetBottomInset(float pixels, float restingPixels)
        {
            if (Mathf.Abs(pixels - bottomInset) < 0.5f && Mathf.Abs(restingPixels - restingInset) < 0.5f) return;
            bottomInset = pixels;
            restingInset = restingPixels;
            ApplyLayout();
        }

        public void Shake(float strength) => shake = Mathf.Max(shake, strength);

        private void Update()
        {
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y || Screen.safeArea != lastSafeArea) ApplyLayout();

            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 2f);
            Vector2 offset = UnityEngine.Random.insideUnitCircle * (shake * 0.3f);
            viewCamera.transform.position = new Vector3(offset.x, offset.y, -10);
        }

        private void ApplyLayout()
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            lastSafeArea = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            float aspect = (float)Screen.width / Screen.height;
            float height = Mathf.Max(minimumHeight, playWidth / aspect);
            viewCamera.orthographicSize = height / 2;
            float covered = (lastSafeArea.yMin + bottomInset) / Screen.height * height;
            float coveredAtRest = (lastSafeArea.yMin + restingInset) / Screen.height * height;
            PlayArea = new Rect(-playWidth / 2, -height / 2 + covered, playWidth, height - covered);
            VerticalScale = (height - covered) / (height - coveredAtRest);

            // Cover the screen, keeping the picture's proportions. The margin hides camera shake.
            Vector2 size = background.sprite.bounds.size;
            float scale = Mathf.Max(height * aspect / size.x, height / size.y) * 1.05f;
            background.transform.localScale = new Vector3(scale, scale, 1);
            LayoutChanged?.Invoke();
        }
    }
}
