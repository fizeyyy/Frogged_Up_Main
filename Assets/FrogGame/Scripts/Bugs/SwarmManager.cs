using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>The ways to hurt a bug. The swarm can learn Tongue and Fling, but never the player's own Sword.</summary>
    public enum AttackMethod { Sword = 0, Tongue = 1, Fling = 2, Divine = 3 }

    /// <summary>
    /// The swarm learns. It counts how its bugs die and regularly grows bubbles against the player's favourite
    /// method. Each bubble has a weak point: the method the player neglects most.
    /// </summary>
    public class SwarmManager : MonoBehaviour
    {
        [Tooltip("Share of new bugs that carry a bubble.")]
        [SerializeField, Range(0, 1)] private float bubbleShare = 0.6f;
        [Tooltip("Damage multiplier of the method the swarm has learned.")]
        [SerializeField, Range(0.05f, 1)] private float resistedDamage = 0.25f;
        [Tooltip("Damage multiplier of the method the bubble is weak to.")]
        [SerializeField, Min(1)] private float weakDamage = 2.5f;
        [Tooltip("Coin multiplier for a kill with the weak method.")]
        [SerializeField, Min(1)] private float weakReward = 2f;

        [Header("Look (Sword, Tongue, Fling)")]
        [SerializeField] private Sprite[] icons = new Sprite[3];
        [SerializeField] private Color[] colors =
            { new Color(0.55f, 0.85f, 1f), new Color(1f, 0.5f, 0.65f), new Color(0.6f, 1f, 0.35f) };

        // The first change follows the stage's start soon, but not on top of its announcement.
        private const float FirstSeconds = 10f;

        private readonly int[] kills = new int[3];
        private MasterBalance balance;
        private ProgressionManager progression;
        private GameEvents events;
        private FrogManager frogs;
        private float timer;

        /// <summary>False until the swarm has adapted for the first time.</summary>
        public bool HasAdapted { get; private set; }
        public AttackMethod Resisted { get; private set; }
        public AttackMethod Weakness { get; private set; }
        public float Progress => 1 - Mathf.Clamp01(timer / balance.swarmSeconds);
        public float WeakReward => weakReward;

        public Sprite GetIcon(AttackMethod method) => icons[(int)method];
        public Color GetColor(AttackMethod method) => colors[(int)method];

        public void Initialize(MasterBalance masterBalance, ProgressionManager progressionManager, GameEvents gameEvents, FrogManager frogManager)
        {
            balance = masterBalance;
            progression = progressionManager;
            events = gameEvents;
            frogs = frogManager;
            timer = FirstSeconds;
            events.OnBugKilled += info => { if (!info.data.isGiant && info.method != AttackMethod.Divine) kills[(int)info.method]++; };
        }

        public void Tick(float deltaTime)
        {
            if (progression.HighestStage < balance.swarmStage)
            {
                timer = FirstSeconds;
                return;
            }
            // Without a frog the sword is the only attack, so there would be no answer to a bubble.
            if (frogs.LivingFrogs.Count == 0)
            {
                HasAdapted = false;
                timer = balance.swarmSeconds;
                return;
            }
            timer -= deltaTime;
            if (timer <= 0) Adapt();
        }

        public void Adapt()
        {
            timer = balance.swarmSeconds;
            // Never the same method twice in a row, so no strategy stays dead.
            int favourite = -1;
            // The sword is left out: tapping and swiping must always work.
            for (int i = 1; i < 3; i++)
            {
                if (HasAdapted && i == (int)Resisted) continue;
                if (favourite < 0 || kills[i] > kills[favourite]) favourite = i;
            }
            int neglected = -1;
            // From the last, so that a tie favours flinging.
            for (int i = 2; i >= 0; i--)
                if (i != favourite && (neglected < 0 || kills[i] < kills[neglected])) neglected = i;

            Resisted = (AttackMethod)favourite;
            Weakness = (AttackMethod)neglected;
            HasAdapted = true;
            Array.Clear(kills, 0, kills.Length);
            events.RaiseSwarmAdapted(Resisted, Weakness);
        }

        public bool RollBubble() => HasAdapted && UnityEngine.Random.value < bubbleShare;

        public float GetDamageFactor(AttackMethod method, AttackMethod resisted, AttackMethod weakness) =>
            method == resisted ? resistedDamage : method == weakness ? weakDamage : 1;
    }
}
