using UnityEngine;

namespace FrogGame
{
    /// <summary>
    /// Links the frogs to the player: every hit by the player hypes them up and makes them attack faster.
    /// When the player stops, they calm down and finally doze off.
    /// </summary>
    public class HypeManager : MonoBehaviour
    {
        [SerializeField] private Color sleepColor = new Color(0.75f, 0.85f, 1f);
        [Tooltip("Seconds between two Z's over a dozing frog.")]
        [SerializeField, Min(0.2f)] private float sleepInterval = 1.6f;

        private MasterBalance balance;
        private FrogManager frogs;
        private VfxManager vfx;
        // A small steady loss, so that the bar really empties.
        private const float SteadyFade = 0.02f;

        private float sleepTimer;
        private int sleeper;

        /// <summary>From 0, dozing, to 1, fully hyped.</summary>
        public float Value { get; private set; } = 0.5f;
        /// <summary>How fast the frogs attack compared with normal.</summary>
        public float FrogSpeed => Mathf.Lerp(balance.dozingFrogSpeed, balance.hypedFrogSpeed, Value);
        public bool IsDozing => Value < 0.1f;

        public void Initialize(MasterBalance masterBalance, GameEvents events, FrogManager frogManager, VfxManager vfxManager)
        {
            balance = masterBalance;
            frogs = frogManager;
            vfx = vfxManager;
            events.OnBugTapped += (_, __) => Add(balance.hypePerHit);
            events.OnFlingHit += (_, __) => Add(balance.hypePerHit);
            events.OnFrogBatted += _ => Add(balance.hypePerHit * 2);
            events.OnHeroPowerUsed += _ => Add(balance.hypePerSpecialAttack);
            frogs.Hype = FrogSpeed;
        }

        private void Add(float amount) => Value = Mathf.Min(1, Value + amount);

        public void Tick(float deltaTime)
        {
            Value = Mathf.Max(0, Value - (Value / balance.hypeFadeSeconds + SteadyFade) * deltaTime);
            frogs.Hype = FrogSpeed;
            if (IsDozing) Snore(deltaTime);
        }

        /// <summary>One frog after the other, so the pond does not fill up with letters.</summary>
        private void Snore(float deltaTime)
        {
            int count = frogs.LivingFrogs.Count;
            sleepTimer -= deltaTime;
            if (sleepTimer > 0 || count == 0) return;
            sleepTimer = sleepInterval / count;
            FrogController frog = frogs.LivingFrogs[++sleeper % count];
            if (!frog.IsAirborne) vfx.ShowText("Zzz", sleepColor, frog.HeadPosition + Vector3.up * 0.3f, 0.9f);
        }
    }
}
