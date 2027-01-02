using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// The levels of the helper frogs in this battle. Every card for a kind of frog counts one point. With enough of them the player can
    /// buy its next level with the gold of the battle, or ignore the offer until the next card for that frog.
    /// </summary>
    public class FrogTraining
    {
        private class Progress
        {
            public int level = 1, points;
            public bool ignored;
        }

        private readonly Dictionary<HelperFrogData, Progress> frogs = new Dictionary<HelperFrogData, Progress>();
        private readonly FrogLevelBalance balance;
        private readonly Func<HelperFrogData, bool> isPresent;
        private readonly Func<int, bool> pay;

        /// <summary>A frog reached a new level.</summary>
        public event Action<HelperFrogData> LeveledUp;

        public int PointsNeeded => balance.cardsPerLevel;
        public int MaximumLevel => balance.prices.Length + 1;

        /// <param name="isFrogPresent">Whether a frog of this kind is in the battle right now.</param>
        /// <param name="payGold">Takes gold from the battle. Returns false when there is not enough.</param>
        public FrogTraining(FrogLevelBalance levels, Func<HelperFrogData, bool> isFrogPresent, Func<int, bool> payGold)
        {
            balance = levels;
            isPresent = isFrogPresent;
            pay = payGold;
        }

        public int GetLevel(HelperFrogData frog) => frogs.TryGetValue(frog, out Progress progress) ? progress.level : 1;
        public int GetPoints(HelperFrogData frog) => frogs.TryGetValue(frog, out Progress progress) ? progress.points : 0;
        public bool IsMaximum(HelperFrogData frog) => GetLevel(frog) >= MaximumLevel;
        /// <summary>For the next level.</summary>
        public int GetPrice(HelperFrogData frog) => IsMaximum(frog) ? 0 : balance.prices[GetLevel(frog) - 1];
        /// <summary>Seconds a frog from a card stays at its present level. 0 = until the end.</summary>
        public float GetStay(HelperFrogData frog) => frog.staySeconds > 0 ? frog.staySeconds + balance.staySeconds * (GetLevel(frog) - 1) : 0;
        public float GetDamageFactor(HelperFrogData frog) => 1 + balance.damage * (GetLevel(frog) - 1);
        public float ExtraStay => balance.staySeconds;

        /// <summary>Counts a card for a frog. Points beyond the ones needed are kept for the level after.</summary>
        public void AddPoint(HelperFrogData frog)
        {
            if (IsMaximum(frog)) return;
            if (!frogs.TryGetValue(frog, out Progress progress)) frogs.Add(frog, progress = new Progress());
            progress.points++;
            progress.ignored = false;
        }

        /// <summary>Whether the next level can be offered now.</summary>
        public bool IsReady(HelperFrogData frog) => frogs.TryGetValue(frog, out Progress progress) && !progress.ignored && !IsMaximum(frog)
            && progress.points >= PointsNeeded && isPresent(frog);

        /// <summary>Fills the list with every frog whose next level is offered.</summary>
        public void FindReady(List<HelperFrogData> results)
        {
            results.Clear();
            foreach (HelperFrogData frog in frogs.Keys)
                if (IsReady(frog)) results.Add(frog);
        }

        /// <summary>Returns false when it is not ready or there is not enough gold.</summary>
        public bool TryLevelUp(HelperFrogData frog)
        {
            if (!IsReady(frog) || !pay(GetPrice(frog))) return false;
            Progress progress = frogs[frog];
            progress.points -= PointsNeeded;
            progress.level++;
            LeveledUp?.Invoke(frog);
            return true;
        }

        /// <summary>Takes the offer back until the next card for this frog.</summary>
        public void Ignore(HelperFrogData frog)
        {
            if (frogs.TryGetValue(frog, out Progress progress)) progress.ignored = true;
        }
    }
}
