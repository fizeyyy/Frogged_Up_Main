using FrogGame;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Red edges of the screen: a flash for every hit, and a heartbeat while little health is left.</summary>
    public class DangerOverlay : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private AudioManager sounds;
        [Tooltip("Share of the health at which the heart begins to beat.")]
        [SerializeField, Range(0, 1)] private float danger = 0.3f;
        [SerializeField, Min(0.2f)] private float beatSeconds = 0.95f;

        private PlayerHealth health;
        private float flash, beat;

        public void Initialize(PlayerHealth playerHealth)
        {
            health = playerHealth;
            health.Hurt += amount => flash = Mathf.Max(flash, Mathf.Clamp01(0.35f + amount / health.Maximum * 3));
            Show(0);
        }

        public void Tick(float deltaTime)
        {
            flash = Mathf.MoveTowards(flash, 0, deltaTime * 2.5f);
            float pulse = 0;
            if (health.IsAlive && health.Current <= health.Maximum * danger)
            {
                beat += deltaTime / beatSeconds;
                if (beat >= 1)
                {
                    beat -= 1;
                    sounds.Play(SoundId.Heartbeat);
                    Haptics.Play(HapticStrength.Light);
                }
                pulse = Mathf.Lerp(0.65f, 0.3f, beat);
            }
            // The first beat comes at once the next time.
            else beat = 1;
            Show(Mathf.Max(flash, pulse));
        }

        private void Show(float alpha)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
            image.enabled = alpha > 0.005f;
        }
    }
}
