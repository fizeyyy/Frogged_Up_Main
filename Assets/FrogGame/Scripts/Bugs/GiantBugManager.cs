using UnityEngine;

namespace FrogGame
{
    public enum GameOverPenalty
    {
        [Tooltip("Go back one stage. Coins, frogs and upgrades are kept.")]
        DropOneStage,
        [Tooltip("Go back to stage 1. Coins, frogs and upgrades are kept.")]
        BackToStageOne,
        [Tooltip("Delete the save and start a new game.")]
        ResetAllProgress
    }

    /// <summary>
    /// Sends one giant bug at a time down the screen, and runs the game over: when the main frog dies,
    /// the player loses a stage and tries again.
    /// </summary>
    public class GiantBugManager : MonoBehaviour, ISaveable
    {
        [SerializeField] private BugData giant;

        [Header("Losing")]
        [SerializeField] private GameOverPenalty penalty = GameOverPenalty.DropOneStage;

        private MasterBalance balance;
        private GameEvents events;
        private BugSpawner bugs;
        private ProgressionManager progression;
        private PondView pond;
        private MainFrog mainFrog;
        private BugController current;
        private int currentId;
        private float timer;

        public BugData Giant => giant;
        /// <summary>Giants defeated in this save.</summary>
        public int Level { get; private set; }
        public bool IsGameOver { get; private set; }
        public GameOverPenalty Penalty => penalty;
        /// <summary>The giant on screen, or null.</summary>
        public BugController Current => current != null && current.SpawnId == currentId && current.IsAlive ? current : null;

        public void Initialize(MasterBalance masterBalance, GameEvents gameEvents, BugSpawner bugSpawner, ProgressionManager progressionManager,
            PondView pondView, MainFrog playerFrog)
        {
            balance = masterBalance;
            events = gameEvents;
            bugs = bugSpawner;
            progression = progressionManager;
            pond = pondView;
            mainFrog = playerFrog;
            mainFrog.Died += Lose;
            timer = balance.firstGiantDelay;

            events.OnBugKilled += info =>
            {
                if (info.data != giant) return;
                Level++;
                current = null;
                timer = balance.giantDelay;
                events.RaiseGiantDefeated();
            };
        }

        public void Tick(float deltaTime)
        {
            if (giant == null || IsGameOver) return;
            if (Current != null) return;
            timer -= deltaTime;
            if (timer > 0) return;
            current = bugs.Spawn(giant, pond.PlayArea.center.x);
            if (current == null) return;
            currentId = current.SpawnId;
            pond.Shake(0.4f);
            events.RaiseGiantSpawned(current);
        }

        private void Lose(BugData killer)
        {
            if (IsGameOver) return;
            IsGameOver = true;
            Time.timeScale = 0;
            events.RaiseGameOver(killer);
        }

        /// <summary>The stage the player continues from after this game over, for the window's text.</summary>
        public int RetryStage => penalty == GameOverPenalty.DropOneStage ? Mathf.Max(1, progression.Stage - 1) : 1;

        /// <summary>Applies the penalty and resumes play. ResetAllProgress is handled by the caller.</summary>
        public void Retry()
        {
            if (!IsGameOver) return;
            progression.SetStage(RetryStage);
            bugs.ClearAll();
            mainFrog.HealFully();
            current = null;
            timer = balance.giantDelay;
            IsGameOver = false;
            Time.timeScale = 1;
        }

        private void OnDestroy()
        {
            // Never leave the game frozen when the scene reloads.
            if (IsGameOver) Time.timeScale = 1;
        }

        public void CaptureState(SaveData save) => save.giantsDefeated = Level;
        public void RestoreState(SaveData save) => Level = save.giantsDefeated;
    }
}
