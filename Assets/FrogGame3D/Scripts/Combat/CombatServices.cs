namespace FroggedUp
{
    /// <summary>What every attack needs: bugs to hit, shots to fire and a way to show it.</summary>
    public class CombatServices
    {
        public EnemySystem Enemies { get; }
        public ShotSystem Shots { get; }
        public CombatFeedback Feedback { get; }
        public RunStats Stats { get; }

        public CombatServices(EnemySystem enemies, ShotSystem shots, CombatFeedback feedback, RunStats stats)
        {
            Enemies = enemies;
            Shots = shots;
            Feedback = feedback;
            Stats = stats;
        }
    }
}
