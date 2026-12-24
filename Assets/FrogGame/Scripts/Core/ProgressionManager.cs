using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Tracks lifetime statistics and turns play time into difficulty.</summary>
    public class ProgressionManager : MonoBehaviour, ISaveable
    {
        private MasterBalance balance;
        private GameEvents events;
        private int startedStage = 1;

        public double TotalBugsEaten { get; private set; }
        public double BugsKilledByTaps { get; private set; }
        public double PlayTimeSeconds { get; private set; }

        /// <summary>The current stage, starting at 1.</summary>
        public int Stage => (int)(PlayTimeSeconds / balance.secondsPerStage) + 1;
        /// <summary>The highest stage ever reached. Decides what is unlocked, so losing a stage never locks anything again.</summary>
        public int HighestStage { get; private set; } = 1;
        public float SecondsToNextStage => (1 - StageProgress) * balance.secondsPerStage;
        /// <summary>How far along the current stage is, from 0 to 1.</summary>
        public float StageProgress => (float)(PlayTimeSeconds / balance.secondsPerStage % 1);

        public double HealthMultiplier => balance.GetHealthMultiplier(Stage);
        public double RewardMultiplier => balance.GetCoinMultiplier(Stage);
        public float BiteMultiplier => balance.GetBiteMultiplier(Stage);
        public float SpeedMultiplier => balance.GetSpeedMultiplier(Stage);
        public float SpawnRateMultiplier => balance.GetSpawnRateMultiplier(Stage);

        public void Initialize(GameConfig gameConfig, GameEvents gameEvents)
        {
            balance = gameConfig.balance;
            events = gameEvents;
            events.OnBugKilled += info =>
            {
                TotalBugsEaten++;
                if (info.frog == null) BugsKilledByTaps++;
            };
        }

        public void Tick(float deltaTime)
        {
            PlayTimeSeconds += deltaTime;
            while (startedStage < Stage)
            {
                startedStage++;
                bool first = startedStage > HighestStage;
                if (first) HighestStage = startedStage;
                events.RaiseStageStarted(startedStage, first);
            }
        }

        /// <summary>Moves to the start of a stage, for example after losing.</summary>
        public void SetStage(int stage)
        {
            PlayTimeSeconds = Math.Max(0, stage - 1) * (double)balance.secondsPerStage;
            startedStage = Stage;
        }

        public void CaptureState(SaveData save)
        {
            save.totalBugsEaten = TotalBugsEaten;
            save.bugsKilledByTaps = BugsKilledByTaps;
            save.playTimeSeconds = PlayTimeSeconds;
            save.highestStage = HighestStage;
        }

        public void RestoreState(SaveData save)
        {
            TotalBugsEaten = save.totalBugsEaten;
            BugsKilledByTaps = save.bugsKilledByTaps;
            PlayTimeSeconds = save.playTimeSeconds;
            startedStage = Stage;
            HighestStage = Math.Max(save.highestStage, Stage);
        }
    }
}
