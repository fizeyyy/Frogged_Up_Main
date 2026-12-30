using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>
    /// Shows one short instruction at a time, above everything else. It can darken the screen around one spot, so that only this
    /// spot can be tapped. Knows nothing about the game and runs on unscaled time, because the game is often paused.
    /// </summary>
    public class TutorialOverlay : MonoBehaviour
    {
        private enum Mode { Hidden, Say, Swipe, Point, Explain }

        private const float AppearSeconds = 0.25f, Beyond = 600;

        [SerializeField] private RectTransform area;
        [SerializeField] private CanvasGroup group;

        [Header("Bubble")]
        [SerializeField] private RectTransform bubble;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text text;
        [Tooltip("Shown when a tap anywhere continues.")]
        [SerializeField] private TMP_Text continueHint;
        [SerializeField, Min(0)] private float bubbleGap = 40;
        [Tooltip("Height of the bubble above the middle of the screen when it points at nothing.")]
        [SerializeField] private float restHeight = -480;

        [Header("Spot")]
        [Tooltip("The dark areas above, below, left and right of the spot. They block taps.")]
        [SerializeField] private RectTransform[] shades = new RectTransform[4];
        [SerializeField] private RectTransform frame;
        [SerializeField, Min(0)] private float framePadding = 14;
        [Tooltip("The finger tip is its pivot.")]
        [SerializeField] private RectTransform hand;
        [Tooltip("Covers the screen while a tap anywhere continues.")]
        [SerializeField] private Button anywhere;
        [Tooltip("Seconds before a tap continues, so nobody skips a text by accident.")]
        [SerializeField, Min(0)] private float readSeconds = 0.6f;

        [Header("Movement")]
        [SerializeField] private RectTransform stick;
        [SerializeField] private RectTransform knob;

        [Header("Flying icon")]
        [SerializeField] private Image flyer;
        [SerializeField, Min(0.1f)] private float flySeconds = 0.55f;

        private readonly Vector3[] corners = new Vector3[4];
        private Mode mode;
        private RectTransform target;
        private Transform worldTarget;
        private Camera worldCamera;
        private float worldSize, age, secondsLeft, flyAge;
        private Vector2 flyFrom;
        private RectTransform flyTo;
        private Action continued;

        public bool IsShown => mode != Mode.Hidden;
        public bool IsFlying => flyer.gameObject.activeSelf;
        /// <summary>The example of a moving thumb. Hidden while the player does it.</summary>
        public bool ShowsExample { get; set; } = true;

        private void Awake()
        {
            anywhere.onClick.AddListener(Continue);
            flyer.gameObject.SetActive(false);
            if (mode == Mode.Hidden) Hide();
        }

        /// <summary>A message that does not get in the way. Disappears after some seconds of game time; 0 = stays.</summary>
        public void Say(string heading, string message, float seconds) => Show(Mode.Say, null, heading, message, seconds);

        /// <summary>Like Say, with a hand that shows something to tap. Everything can still be tapped.</summary>
        public void Suggest(RectTransform place, string heading, string message) => Show(Mode.Say, place, heading, message, 0);

        /// <summary>Shows how to steer.</summary>
        public void Swipe(string heading, string message) => Show(Mode.Swipe, null, heading, message, 0);

        /// <summary>Only this place can be tapped until the overlay is hidden. May be called every frame.</summary>
        public void Point(RectTransform place, string heading, string message) => Show(Mode.Point, place, heading, message, 0);

        /// <summary>Points something out. A tap anywhere continues.</summary>
        public void Explain(RectTransform place, string heading, string message, Action onContinue)
        {
            Show(Mode.Explain, place, heading, message, 0);
            continued = onContinue;
        }

        /// <param name="size">Size of the spot in canvas units.</param>
        public void Explain(Transform place, Camera view, float size, string heading, string message, Action onContinue)
        {
            Explain(null, heading, message, onContinue);
            worldTarget = place;
            worldCamera = view;
            worldSize = size;
        }

        /// <summary>Sends a picture from one place on the screen to another.</summary>
        public void Fly(Sprite picture, Vector2 fromScreen, RectTransform to)
        {
            flyer.sprite = picture;
            flyFrom = ToLocal(fromScreen);
            flyTo = to;
            flyAge = 0;
            flyer.gameObject.SetActive(true);
            TickFlyer(0);
        }

        public void Hide()
        {
            mode = Mode.Hidden;
            target = null;
            worldTarget = null;
            continued = null;
            group.alpha = 0;
            group.blocksRaycasts = false;
            Arrange();
        }

        private void Show(Mode next, RectTransform place, string heading, string message, float seconds)
        {
            // The same instruction again, so it does not start over.
            if (mode == next && target == place && title.text == heading && text.text == message) return;
            Hide();
            mode = next;
            target = place;
            title.text = heading;
            title.gameObject.SetActive(!string.IsNullOrEmpty(heading));
            text.text = message;
            secondsLeft = seconds > 0 ? seconds : float.PositiveInfinity;
            age = 0;
            ShowsExample = true;
            group.blocksRaycasts = mode is Mode.Point or Mode.Explain;
            Arrange();
        }

        private void Continue()
        {
            if (mode != Mode.Explain || age < readSeconds) return;
            Action action = continued;
            Hide();
            action?.Invoke();
        }

        private void LateUpdate()
        {
            TickFlyer(Time.unscaledDeltaTime);
            if (mode == Mode.Hidden) return;
            age += Time.unscaledDeltaTime;
            secondsLeft -= Time.deltaTime;
            if (secondsLeft <= 0)
            {
                Hide();
                return;
            }
            Keyboard keyboard = Keyboard.current;
            if (mode == Mode.Explain && keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
            {
                Continue();
                if (mode == Mode.Hidden) return;
            }
            Arrange();
        }

        /// <summary>Places everything. Runs every frame, because the spot can move.</summary>
        private void Arrange()
        {
            bool hasSpot = TryGetSpot(out Rect spot), dark = mode is Mode.Point or Mode.Explain;
            group.alpha = mode == Mode.Hidden ? 0 : Mathf.Clamp01(Mathf.Min(age / AppearSeconds, secondsLeft / 0.3f));

            foreach (RectTransform shade in shades) shade.gameObject.SetActive(dark);
            if (dark) PlaceShades(hasSpot ? spot : new Rect(0, 0, 0, 0));
            frame.gameObject.SetActive(hasSpot && dark);
            if (hasSpot && dark)
            {
                float pulse = framePadding + 6 + 6 * Mathf.Sin(Time.unscaledTime * 6);
                frame.anchoredPosition = spot.center;
                frame.sizeDelta = spot.size + Vector2.one * (pulse * 2);
            }
            anywhere.gameObject.SetActive(mode == Mode.Explain);
            continueHint.gameObject.SetActive(mode == Mode.Explain);
            continueHint.alpha = age < readSeconds ? 0 : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5);

            // Points up at the spot, or down when there is no room below it.
            bool swipes = mode == Mode.Swipe && ShowsExample, points = hasSpot && mode is Mode.Point or Mode.Say && hasSpot, fromAbove = hasSpot && spot.center.y < area.rect.yMin + 330;
            stick.gameObject.SetActive(swipes);
            hand.gameObject.SetActive(swipes || points);
            if (swipes)
            {
                // Out to one side, back, and out to the next one.
                float turn = Time.unscaledTime * 0.7f, angle = Mathf.Floor(turn) * 100 * Mathf.Deg2Rad, reach = Mathf.Sin(Mathf.Repeat(turn, 1) * Mathf.PI) * 95;
                knob.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
                hand.anchoredPosition = stick.anchoredPosition + knob.anchoredPosition;
                hand.localRotation = Quaternion.identity;
            }
            else if (points)
            {
                float bob = 12 + 14 * Mathf.Sin(Time.unscaledTime * 7);
                hand.anchoredPosition = spot.center + new Vector2(0, fromAbove ? bob : -bob);
                hand.localRotation = Quaternion.Euler(0, 0, fromAbove ? 180 : 0);
            }
            PlaceBubble(hasSpot, spot, points);
        }

        private void PlaceBubble(bool hasSpot, Rect spot, bool points)
        {
            bubble.gameObject.SetActive(mode != Mode.Hidden);
            if (mode == Mode.Hidden) return;
            bool titled = title.gameObject.activeSelf;
            float width = bubble.sizeDelta.x, titleHeight = titled ? 78 : 0, textHeight = text.GetPreferredValues(text.text, text.rectTransform.rect.width, 0).y;
            float height = 58 + titleHeight + textHeight + 46;
            bubble.sizeDelta = new Vector2(width, height);
            text.rectTransform.anchoredPosition = new Vector2(0, -(52 + titleHeight));
            text.rectTransform.sizeDelta = new Vector2(text.rectTransform.sizeDelta.x, textHeight);

            float y = restHeight;
            // A level-up fills the middle of the screen, so its hint stays at the bottom.
            if (hasSpot && mode != Mode.Say)
            {
                float room = framePadding + bubbleGap + height / 2;
                // The hand sticks out of a small spot.
                float handRoom = points ? Mathf.Max(0, hand.rect.height - spot.height / 2) : 0, hintRoom = mode == Mode.Explain ? 70 : 0;
                y = spot.yMin - room - handRoom;
                // Below, unless the spot is too close to the lower edge.
                if (y - height / 2 - hintRoom - 40 < area.rect.yMin) y = spot.yMax + room + hintRoom + (spot.center.y < area.rect.yMin + 330 ? handRoom : 0);
            }
            else if (mode == Mode.Say && hasSpot) y = area.rect.yMin + height / 2 + 60;
            float edge = height / 2 + 40;
            y = Mathf.Clamp(y, area.rect.yMin + edge, area.rect.yMax - edge);
            bubble.anchoredPosition = new Vector2(0, y);
            continueHint.rectTransform.anchoredPosition = new Vector2(0, y - height / 2 - 34);
            bubble.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1, Easing.OutBack(Mathf.Clamp01(age / AppearSeconds)));
        }

        private void PlaceShades(Rect hole)
        {
            hole.xMin -= framePadding;
            hole.xMax += framePadding;
            hole.yMin -= framePadding;
            hole.yMax += framePadding;
            Rect all = area.rect;
            // Reaches beyond the edge, because the area can be smaller than the screen.
            float left = Mathf.Min(all.xMin, hole.xMin) - Beyond, right = Mathf.Max(all.xMax, hole.xMax) + Beyond, bottom = Mathf.Min(all.yMin, hole.yMin) - Beyond, top = Mathf.Max(all.yMax, hole.yMax) + Beyond;
            Place(shades[0], left, hole.yMax, right, top);
            Place(shades[1], left, bottom, right, hole.yMin);
            Place(shades[2], left, hole.yMin, hole.xMin, hole.yMax);
            Place(shades[3], hole.xMax, hole.yMin, right, hole.yMax);
        }

        private static void Place(RectTransform item, float left, float bottom, float right, float top)
        {
            item.anchoredPosition = new Vector2(left + right, bottom + top) / 2;
            item.sizeDelta = new Vector2(right - left, top - bottom);
        }

        private bool TryGetSpot(out Rect spot)
        {
            spot = default;
            if (worldTarget != null)
            {
                Vector2 middle = ToLocal(worldCamera.WorldToScreenPoint(worldTarget.position + Vector3.up * 0.6f));
                spot = new Rect(middle - Vector2.one * (worldSize / 2), Vector2.one * worldSize);
                return true;
            }
            if (target == null || !target.gameObject.activeInHierarchy) return false;
            spot = GetRect(target);
            return true;
        }

        /// <summary>All canvases are drawn straight to the screen, so their world corners are pixels.</summary>
        private Rect GetRect(RectTransform item)
        {
            item.GetWorldCorners(corners);
            Vector2 low = ToLocal(corners[0]), high = low;
            for (int i = 1; i < 4; i++)
            {
                Vector2 corner = ToLocal(corners[i]);
                low = Vector2.Min(low, corner);
                high = Vector2.Max(high, corner);
            }
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        private Vector2 ToLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out Vector2 local);
            return local;
        }

        private void TickFlyer(float deltaTime)
        {
            if (!flyer.gameObject.activeSelf) return;
            flyAge += deltaTime;
            float t = Mathf.Clamp01(flyAge / flySeconds);
            Vector2 goal = GetRect(flyTo).center;
            flyer.rectTransform.anchoredPosition = Vector2.Lerp(flyFrom, goal, t * t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 130);
            flyer.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0.45f, t);
            if (t >= 1) flyer.gameObject.SetActive(false);
        }
    }
}
