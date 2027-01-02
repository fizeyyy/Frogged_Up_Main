using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Pauses the run at a level-up, offers cards and applies the chosen one. Several level-ups follow each other.</summary>
    public class LevelUpController : MonoBehaviour
    {
        [SerializeField] private CardLibrary library;
        [SerializeField] private LevelUpPanel panel;

        private readonly List<RunCard> offer = new List<RunCard>();
        private readonly List<HelperFrogData> trained = new List<HelperFrogData>();
        private ExperienceSystem experience;
        private CardContext context;
        private int waiting;
        private float previousTimeScale = 1;

        public CardDeck Deck { get; private set; }
        public IReadOnlyList<RunCard> Offer => offer;
        /// <summary>The run stands still while cards are shown.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Decided in advance for some levels. Can be null.</summary>
        public IReadOnlyList<PlannedOffer> Plan { get; set; }
        /// <summary>Only cards for which this is true can be chosen. Null = all.</summary>
        public Predicate<RunCard> Filter { get; set; }

        public event Action Opened;
        public event Action<RunCard> Chosen;

        /// <param name="isAllowed">Which cards may be offered.</param>
        public void Initialize(ExperienceSystem experienceSystem, CardContext cardContext, Predicate<RunCard> isAllowed)
        {
            experience = experienceSystem;
            context = cardContext;
            Deck = new CardDeck(library, isAllowed);
            experience.LeveledUp += () => waiting++;
            context.Squad.Left += frog => Deck.Return(frog.Data);
            panel.Initialize(Choose);
        }

        /// <summary>Takes a card without asking, for what the hero brings along from the start.</summary>
        public void Give(RunCard card)
        {
            context.IsFromStart = true;
            Deck.Take(card, context);
            context.IsFromStart = false;
        }

        /// <summary>Called at the end of a frame, so a level-up never interrupts other systems halfway.</summary>
        public void Tick()
        {
            if (IsOpen || waiting == 0 || !context.Health.IsAlive) return;
            IsOpen = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0;
            ShowNext();
        }

        /// <param name="index">Position in the offer.</param>
        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= offer.Count) return;
            RunCard card = offer[index];
            if (Filter != null && !Filter(card)) return;
            Deck.Take(card, context);
            Deck.FindTrained(card, trained);
            foreach (HelperFrogData frog in trained) Deck.Training.AddPoint(frog);
            Chosen?.Invoke(card);
            if (waiting > 0) ShowNext();
            else Close();
        }

        private void ShowNext()
        {
            // The level this offer belongs to, when several came at once.
            int level = experience.Level - waiting + 1;
            waiting--;
            Deck.Deal(level, panel.Choices, offer, FindPlan(level));
            if (offer.Count == 0)
            {
                Close();
                return;
            }
            panel.Show(level, offer, Deck);
            Opened?.Invoke();
        }

        private IReadOnlyList<RunCard> FindPlan(int level)
        {
            if (Plan == null) return null;
            foreach (PlannedOffer planned in Plan)
                if (planned.heroLevel == level) return planned.cards;
            return null;
        }

        /// <summary>The place of a card on the screen, while it is offered.</summary>
        public RectTransform GetPlace(int index) => panel.GetPlace(index);

        private void Close()
        {
            IsOpen = false;
            Time.timeScale = previousTimeScale;
            panel.Hide();
        }

        private void OnDestroy()
        {
            if (IsOpen) Time.timeScale = previousTimeScale;
        }
    }
}
