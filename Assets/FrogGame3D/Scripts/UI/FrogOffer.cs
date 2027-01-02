using System;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>A note at the side of the screen: a frog can reach its next level. A tap buys it, a swipe to the side ignores it.</summary>
    public class FrogOffer : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float ShakeSeconds = 0.35f;

        [SerializeField] private RectTransform plate;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text price;
        [SerializeField] private Color affordableColor = Color.white;
        [SerializeField] private Color expensiveColor = new Color(1f, 0.45f, 0.4f);
        [Tooltip("A swipe this far ignores the offer, in canvas units.")]
        [SerializeField, Min(20)] private float swipeDistance = 130f;

        private Action<HelperFrogData> tapped, swiped;
        private float offset, shakeLeft, grab;
        private bool dragging, leaving;
        private int shownPrice = -1;
        private float side;

        /// <summary>Null while the note is free.</summary>
        public HelperFrogData Frog { get; private set; }
        /// <summary>Slides out and takes no more input.</summary>
        public bool IsLeaving => leaving;

        public void Initialize(Action<HelperFrogData> onTapped, Action<HelperFrogData> onSwiped)
        {
            tapped = onTapped;
            swiped = onSwiped;
            gameObject.SetActive(false);
        }

        public void Show(HelperFrogData frog, int nextLevel)
        {
            Frog = frog;
            portrait.sprite = frog.icon;
            title.text = $"{frog.displayName}\n<size=125%>LEVEL {nextLevel}</size>";
            shownPrice = -1;
            shakeLeft = 0;
            dragging = leaving = false;
            // Comes in from the left.
            offset = -plate.rect.width * 1.3f;
            gameObject.SetActive(true);
            Place();
        }

        public void Hide(float direction = -1)
        {
            if (Frog == null || leaving) return;
            leaving = true;
            dragging = false;
            side = direction;
        }

        public void Shake() => shakeLeft = ShakeSeconds;

        public void Tick(int gold, int cost)
        {
            if (Frog == null) return;
            if (!leaving && cost != shownPrice)
            {
                shownPrice = cost;
                price.text = cost.ToString();
            }
            price.color = gold >= shownPrice ? affordableColor : expensiveColor;
            float deltaTime = Time.unscaledDeltaTime;
            shakeLeft -= deltaTime;
            if (leaving)
            {
                offset += side * plate.rect.width * 5 * deltaTime;
                if (Mathf.Abs(offset) > plate.rect.width * 1.3f)
                {
                    Frog = null;
                    gameObject.SetActive(false);
                    return;
                }
            }
            else if (!dragging) offset = Mathf.Lerp(offset, 0, 1 - Mathf.Exp(-12 * deltaTime));
            Place();
        }

        private void Place()
        {
            float shake = shakeLeft > 0 ? Mathf.Sin(shakeLeft * 60) * 14 * shakeLeft / ShakeSeconds : 0;
            plate.anchoredPosition = new Vector2(offset + shake, 0);
            group.alpha = Mathf.Clamp01(1.3f - Mathf.Abs(offset) / plate.rect.width);
            // Breathes a little, so it is noticed.
            plate.localScale = Vector3.one * (leaving || dragging ? 1 : 1 + 0.02f * Mathf.Sin(Time.unscaledTime * 5));
        }

        public void OnPointerClick(PointerEventData data)
        {
            // Unity also reports the end of a swipe as a click.
            if (!data.dragging && !leaving && Frog != null) tapped(Frog);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (leaving || Frog == null) return;
            dragging = true;
            grab = GetX(data) - offset;
        }

        public void OnDrag(PointerEventData data)
        {
            if (dragging) offset = GetX(data) - grab;
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (!dragging) return;
            dragging = false;
            if (Mathf.Abs(offset) < swipeDistance) return;
            HelperFrogData frog = Frog;
            Hide(Mathf.Sign(offset));
            swiped(frog);
        }

        private float GetX(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out Vector2 point);
            return point.x;
        }
    }
}
