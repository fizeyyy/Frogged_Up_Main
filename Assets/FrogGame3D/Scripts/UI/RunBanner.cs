using FrogGame;
using TMPro;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Short announcements in the upper half of the screen.</summary>
    public class RunBanner : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField, Min(0.5f)] private float seconds = 2.6f;
        [SerializeField] private Color calm = Color.white;
        [SerializeField] private Color danger = new Color(1f, 0.4f, 0.3f);

        [SerializeField] private AttackPalette palette;

        private float age = float.MaxValue;

        public void Initialize(RunController run, BossDirector boss, SwarmMemory swarm)
        {
            group.alpha = 0;
            boss.Arrived += enemy => Show(enemy.Data.displayName.ToUpperInvariant(), (run.Battle == null ? $"Level {run.PondLevel}\n" : "") + (enemy.Brain is BossBrain brain ? brain.Current.hint : ""), danger);
            boss.PhaseChanged += phase => Show(phase.title, phase.hint, danger);
            swarm.Adapted += () => Show("BUBBLES",
                $"They block {palette.GetLabel(swarm.Resisted)}\nPop them with <color=#{ColorUtility.ToHtmlStringRGB(palette.GetColor(swarm.Weakness))}>{palette.GetLabel(swarm.Weakness)}</color>", calm);
        }

        private void Show(string text, string detail, Color color)
        {
            title.text = text;
            title.color = color;
            subtitle.text = detail;
            age = 0;
        }

        public void Tick(float deltaTime)
        {
            if (age > seconds) return;
            age += deltaTime;
            group.alpha = Mathf.Min(Mathf.Clamp01(age / 0.15f), Mathf.Clamp01((seconds - age) / 0.4f));
            content.localScale = Vector3.one * Mathf.LerpUnclamped(1.6f, 1, Easing.OutBack(Mathf.Clamp01(age / 0.3f)));
        }
    }
}
