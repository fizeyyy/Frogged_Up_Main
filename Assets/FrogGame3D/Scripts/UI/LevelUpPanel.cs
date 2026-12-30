using System;
using System.Collections.Generic;
using FrogGame;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FroggedUp
{
    /// <summary>Shows the cards of a level-up. Runs on unscaled time, because the game is paused.</summary>
    public class LevelUpPanel : MonoBehaviour
    {
        private const float CardDelay = 0.07f, CardSeconds = 0.28f;

        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform heading;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private List<CardView> cards = new List<CardView>();
        [Tooltip("Colours for Frog, Player, Combat, Special.")]
        [SerializeField] private Color[] categoryColors = new Color[4];
        [Tooltip("Seconds before a card can be chosen, so nobody picks one by accident while steering.")]
        [SerializeField, Min(0)] private float inputDelay = 0.45f;

        private Action<int> choose;
        private float age;
        private int shown;

        public int Choices => cards.Count;
        public RectTransform GetPlace(int index) => (RectTransform)cards[index].transform;

        public void Initialize(Action<int> onChoose)
        {
            choose = onChoose;
            for (int i = 0; i < cards.Count; i++)
            {
                int index = i;
                cards[i].Initialize(() => Pick(index));
            }
            gameObject.SetActive(false);
        }

        public void Show(int level, IReadOnlyList<RunCard> offer, CardDeck deck)
        {
            shown = offer.Count;
            levelText.text = $"Level {level}: pick one";
            for (int i = 0; i < cards.Count; i++)
            {
                bool used = i < shown;
                cards[i].gameObject.SetActive(used);
                if (used) cards[i].Show(offer[i], deck.GetLevel(offer[i]), categoryColors[(int)offer[i].category]);
            }
            age = 0;
            gameObject.SetActive(true);
            Animate();
        }

        public void Hide() => gameObject.SetActive(false);

        private void Pick(int index)
        {
            if (age >= inputDelay) choose(index);
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            Animate();
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            for (int i = 0; i < shown; i++)
            {
                if (!keyboard[Key.Digit1 + i].wasPressedThisFrame) continue;
                Pick(i);
                return;
            }
        }

        private void Animate()
        {
            group.alpha = Mathf.Clamp01(age / 0.15f);
            heading.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1, Easing.OutBack(Mathf.Clamp01(age / 0.3f)));
            for (int i = 0; i < shown; i++)
            {
                float t = Mathf.Clamp01((age - 0.05f - i * CardDelay) / CardSeconds);
                cards[i].transform.localScale = Vector3.one * (t <= 0 ? 0 : Mathf.LerpUnclamped(0.6f, 1, Easing.OutBack(t)));
            }
        }
    }
}
