using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    public enum SoundId
    {
        BugTap, BugDeath, TongueAttack, BugEaten, CoinEarned,
        FrogPurchased, UpgradePurchased, FrogDeath, ButtonClick, Reward,
        StageUp,
        // Only used by the 3D game. New ones go to the end, because assets store the number.
        SwordSwing, SwordHit, CriticalHit, ArmorBlock, Throw, Explosion, Freeze, Pearl,
        HeroHurt, HeroDeath, HeroRevive, LevelUp, CardChosen, GodReady, GodSlash, WarCry, BladeStorm,
        BossArrive, BossRoar, BossCharge, BossSlam, BossShoot, BossImpact, BossStunned, BossDefeated,
        BossShriek, BossBurrow, BossDust, BossBurst, BossWeb, BossSlice, BossFly, BossDive, BossRoll, BossQuake,
        Bubbles, Victory, Defeat, Denied, Heartbeat, Streak, PageOpen
    }

    [CreateAssetMenu(menuName = "Game Data/Config/Audio Library", fileName = "AudioLibrary", order = 24)]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public SoundId sound;
            [Tooltip("One is picked at random. Leave empty for silence.")]
            public AudioClip[] clips;
            [Range(0, 1)] public float volume = 1f;
            [Tooltip("Random pitch variation.")]
            [Range(0, 0.5f)] public float pitchVariation = 0.08f;
            [Tooltip("Shortest time between two plays, so busy moments do not get noisy.")]
            [Min(0)] public float minimumGap = 0.05f;
        }

        public AudioClip music;
        [Tooltip("Optional. Exactly as long as the music, and mixed in when it gets exciting.")]
        public AudioClip musicLayer;
        [Range(0, 1)] public float musicVolume = 0.5f;
        public List<Entry> sounds = new List<Entry>();
    }
}
