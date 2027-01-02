using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Shows which frogs can reach their next level. More offers than notes wait for their turn.</summary>
    public class FrogOffers : MonoBehaviour
    {
        [SerializeField] private List<FrogOffer> notes = new List<FrogOffer>();

        private readonly List<HelperFrogData> ready = new List<HelperFrogData>();
        private FrogTraining training;
        private RunController run;
        private CombatFeedback feedback;

        /// <param name="frogTraining">Null in the tutorial battles, which have no frog levels.</param>
        public void Initialize(FrogTraining frogTraining, RunController runController, CombatFeedback combatFeedback)
        {
            training = frogTraining;
            run = runController;
            feedback = combatFeedback;
            foreach (FrogOffer note in notes) note.Initialize(Buy, frog => training.Ignore(frog));
        }

        private void Buy(HelperFrogData frog)
        {
            if (run.IsOver || run.IsFallen || Time.timeScale <= 0) return;
            if (training.TryLevelUp(frog)) return;
            feedback.PlayDenied();
            foreach (FrogOffer note in notes)
                if (note.Frog == frog) note.Shake();
        }

        public void Tick()
        {
            if (training == null) return;
            training.FindReady(ready);
            if (run.IsOver || run.IsFallen) ready.Clear();
            foreach (FrogOffer note in notes)
            {
                if (note.Frog == null) continue;
                // Bought, ignored, or the frog has left.
                if (!ready.Remove(note.Frog)) note.Hide();
                note.Tick(run.Coins, training.GetPrice(note.Frog));
            }
            foreach (FrogOffer note in notes)
            {
                if (note.Frog != null || ready.Count == 0) continue;
                note.Show(ready[0], training.GetLevel(ready[0]) + 1);
                ready.RemoveAt(0);
                feedback.PlayOffer();
            }
        }
    }
}
