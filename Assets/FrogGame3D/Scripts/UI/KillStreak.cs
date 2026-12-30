using System;
using FrogGame;
using TMPro;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Counts bugs beaten in quick succession. Round numbers are cheered and charge the God Slash a little.</summary>
    public class KillStreak : MonoBehaviour
    {
        [Serializable]
        public class Milestone
        {
            [Min(1)] public int kills = 25;
            public string word = "";
            public Color color = Color.white;
        }

        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text count;
        [SerializeField] private TMP_Text word;
        [SerializeField] private AudioManager sounds;
        [Tooltip("Seconds without a kill until it ends.")]
        [SerializeField, Min(0.2f)] private float seconds = 2f;
        [Tooltip("Not shown below this.")]
        [SerializeField, Min(1)] private int minimum = 8;
        [SerializeField] private Milestone[] milestones = Array.Empty<Milestone>();
        [Tooltip("Part of a full God Slash that every milestone charges.")]
        [SerializeField, Range(0, 1)] private float charge = 0.05f;

        private GodSlash slash;
        private float left, punch, wordLeft;
        private int kills;

        public int Kills => kills;

        public void Initialize(EnemySystem enemies, GodSlash godSlash)
        {
            slash = godSlash;
            group.alpha = 0;
            word.text = "";
            enemies.Killed += _ => Add();
        }

        private void Add()
        {
            kills = left > 0 ? kills + 1 : 1;
            left = seconds;
            if (kills < minimum) return;
            punch = Mathf.Max(punch, 0.35f);
            count.text = "x" + kills;
            foreach (Milestone milestone in milestones)
            {
                if (milestone.kills != kills) continue;
                punch = 1;
                wordLeft = 1.6f;
                word.text = milestone.word;
                word.color = count.color = milestone.color;
                sounds.Play(SoundId.Streak);
                Haptics.Play(HapticStrength.Light);
                slash.AddCharge(charge);
            }
        }

        public void Tick(float deltaTime)
        {
            left -= deltaTime;
            bool visible = left > 0 && kills >= minimum;
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1 : 0, deltaTime * (visible ? 8 : 3));
            if (left <= 0 && group.alpha <= 0) count.color = Color.white;
            punch = Mathf.MoveTowards(punch, 0, deltaTime * 4);
            content.localScale = Vector3.one * (1 + punch * 0.35f);
            if (wordLeft <= 0) return;
            wordLeft -= deltaTime;
            if (wordLeft <= 0) word.text = "";
        }
    }
}
