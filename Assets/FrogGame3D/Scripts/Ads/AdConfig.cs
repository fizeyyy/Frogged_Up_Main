using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Which ads are shown, how often, and what the hero gets for watching.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Ads", fileName = "Ads")]
    public class AdConfig : ScriptableObject
    {
        /// <summary>Whom the game is made for. Must match the answers in the store's forms.</summary>
        public enum Audience { General, Teens, Children }
        /// <summary>Google's ratings for the content of ads.</summary>
        public enum Rating { G, PG, T, MA }

        /// <summary>The ad units of one platform, as listed in AdMob.</summary>
        [Serializable]
        public class Units
        {
            public string rewarded;
            public string interstitial;
        }

        [Header("AdMob (more in Frogged Up 3D > Ads and Purchases Setup)")]
        [Tooltip("Google's own test ads. They pay nothing. Switch this off only for the build that goes to the store.")]
        public bool testAds = true;
        public Units android = new Units();
        public Units ios = new Units();
        [Tooltip("Must match the target audience in the store. Tells Google to treat every player as a teen or a child.")]
        public Audience audience = Audience.General;
        [Tooltip("Ads never go beyond this. G = for everyone, PG = with parents, T = teens, MA = adults.")]
        public Rating highestRating = Rating.PG;

        [Header("Revive")]
        [Tooltip("Share of the full health.")]
        [Range(0.1f, 1)] public float reviveHealth = 0.5f;
        [Tooltip("Seconds without damage afterwards.")]
        [Min(0)] public float reviveShield = 2.5f;
        [Tooltip("Bugs this close are thrown back.")]
        [Min(0)] public float reviveRadius = 7;
        [Min(0)] public float revivePush = 22;

        [Header("Interstitial (after leaving the result of a run)")]
        [Tooltip("Runs since the last one, or since the game was started.")]
        [Min(1)] public int runsBetween = 3;
        [Tooltip("Seconds since the last one, or since the game was started.")]
        [Min(0)] public float secondsBetween = 240;
        [Tooltip("Never after a run that was shorter than this.")]
        [Min(0)] public float minimumRunSeconds = 60;
    }
}
