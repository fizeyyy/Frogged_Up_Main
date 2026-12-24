using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>
    /// The big moment when a stage begins: a flash, a ribbon that rushes across the screen, and a card
    /// for everything the stage makes available.
    /// </summary>
    public class StageBanner : MonoBehaviour
    {
        [SerializeField] private Image flash;
        [SerializeField] private CanvasGroup ribbon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text placeText;

        [Header("Cards")]
        [SerializeField] private RectTransform cardRoot;
        [Tooltip("Copied once for every card. Stays hidden itself.")]
        [SerializeField] private StageCard cardTemplate;
        [SerializeField, Min(1)] private int maximumCards = 4;
        [Tooltip("In the order of the Hero Power list.")]
        [SerializeField] private Sprite[] powerIcons = new Sprite[4];

        [Header("Timing")]
        [Tooltip("Seconds on screen when the stage has nothing new.")]
        [SerializeField, Min(1)] private float shortSeconds = 2.2f;
        [Tooltip("Seconds on screen with cards, so there is time to read them.")]
        [SerializeField, Min(1)] private float longSeconds = 3.6f;

        private const float EnterSeconds = 0.3f, ExitSeconds = 0.3f, FirstCardDelay = 0.55f, CardGap = 0.16f;
        private static readonly string[] PowerNames = { "Blade Storm", "War Cry", "Frog Storm", "God Slash" };

        private readonly List<StageCard> cards = new List<StageCard>();
        private UIContext context;
        private RectTransform ribbonRect;
        private Vector2 ribbonHome, cardHome;
        private float time, duration;
        private int cardCount;

        public bool IsShowing { get; private set; }

        public void Initialize(UIContext uiContext)
        {
            context = uiContext;
            ribbonRect = (RectTransform)ribbon.transform;
            ribbonHome = ribbonRect.anchoredPosition;
            cardHome = cardRoot.anchoredPosition;
            cardTemplate.gameObject.SetActive(false);
            context.Events.OnStageStarted += Show;
            context.Events.OnGameOver += _ => Hide();
            Hide();
        }

        private void Show(int stage, bool first)
        {
            title.text = $"STAGE {stage}";
            placeText.text = context.Celebration.GetPlaceName(stage);
            cardCount = 0;
            // On the way back up after losing, nothing is new.
            if (first) AddCards(stage);
            for (int i = cardCount; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
            time = 0;
            duration = cardCount > 0 ? longSeconds : shortSeconds;
            IsShowing = true;
            ribbon.gameObject.SetActive(true);
            flash.gameObject.SetActive(true);
            cardRoot.gameObject.SetActive(true);
            Animate();
        }

        private void Hide()
        {
            IsShowing = false;
            ribbon.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
            cardRoot.gameObject.SetActive(false);
        }

        private void AddCards(int stage)
        {
            int heroLevel = context.HeroLevels.GetLevelUnlockedAt(stage);
            if (heroLevel > 0)
                AddCard($"FROG LEVEL {heroLevel}", context.HeroLevels.GetLevel(heroLevel).title,
                    context.HeroLevels.GetLevel(heroLevel).Icon, new Color(1f, 0.6f, 0.25f));
            foreach (FrogData frog in context.Database.frogs)
                if (frog != null && frog.availableInShop && frog.unlockStage == stage)
                    AddCard("NEW FROG", frog.displayName, frog.ShopIcon, new Color(0.45f, 0.9f, 0.35f));
            foreach (HeroPower power in Enum.GetValues(typeof(HeroPower)))
                if (context.Powers.GetUnlockStage(power) == stage)
                    AddCard("NEW ATTACK", PowerNames[(int)power], powerIcons[(int)power], new Color(0.4f, 0.8f, 1f));
            // Bugs come before upgrades: the player meets them without opening a shop.
            foreach (BugData bug in context.Database.bugs)
                if (bug != null && !bug.isGiant && bug.spawnWeight > 0 && bug.firstStage == stage)
                    AddCard("NEW BUG", bug.displayName, bug.bugSprite, new Color(1f, 0.45f, 0.4f));
            foreach (UpgradeData upgrade in context.Database.upgrades)
                if (upgrade != null && upgrade.unlockStage == stage)
                    AddCard("NEW UPGRADE", upgrade.displayName, upgrade.icon, new Color(1f, 0.82f, 0.3f));
        }

        private void AddCard(string kind, string label, Sprite icon, Color color)
        {
            if (cardCount >= maximumCards) return;
            if (cardCount == cards.Count) cards.Add(Instantiate(cardTemplate, cardRoot));
            StageCard card = cards[cardCount++];
            card.gameObject.SetActive(true);
            card.Setup(kind, label, icon, color);
        }

        private void Update()
        {
            if (!IsShowing) return;
            time += Time.deltaTime;
            if (time >= duration) Hide();
            else Animate();
        }

        private void Animate()
        {
            Color white = flash.color;
            white.a = 0.6f * (1 - Mathf.Clamp01(time / 0.4f));
            flash.color = white;

            // In from the right and out to the left, like walking on to the next place.
            float width = ((RectTransform)transform).rect.width;
            float enter = Easing.OutCubic(Mathf.Clamp01(time / EnterSeconds));
            float exit = Mathf.Clamp01((time - (duration - ExitSeconds)) / ExitSeconds);
            float slide = (1 - enter - exit * exit) * width;
            ribbonRect.anchoredPosition = ribbonHome + new Vector2(slide, 0);
            cardRoot.anchoredPosition = cardHome + new Vector2(-exit * exit * width, 0);

            // The title lands after the ribbon.
            float land = Mathf.Clamp01((time - 0.15f) / 0.25f);
            title.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1, Easing.OutCubic(land));
            title.alpha = land;

            for (int i = 0; i < cardCount; i++)
                cards[i].transform.localScale =
                    Vector3.one * Mathf.Max(0, Easing.OutBack(Mathf.Clamp01((time - FirstCardDelay - i * CardGap) / 0.28f)));
        }
    }
}
