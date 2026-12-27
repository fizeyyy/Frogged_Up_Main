using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    public enum UnlockKind
    {
        Frog,
        [Tooltip("An automatic special attack.")] Ability,
        [Tooltip("The attack the player triggers. Always equipped, because there is only one.")] Ultimate
    }

    /// <summary>
    /// A helper frog or ability the player can own. It can be bought once the player level is high enough. Only equipped ones
    /// are offered as cards during a run.
    /// </summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Unlock", fileName = "New Unlock")]
    public class UnlockData : GameDataAsset
    {
        [Header("Presentation")]
        public Sprite icon;
        [Tooltip("One or two words, such as BOMBER.")]
        public string role;
        public Color color = Color.white;

        [Header("Content")]
        public UnlockKind kind;
        [Tooltip("The card that brings it into a run. Empty for the ultimate.")]
        public RunCard card;

        [Header("Unlocking")]
        [Tooltip("Owned from the beginning. Level and price are ignored.")]
        public bool startsOwned;
        [Min(1)] public int requiredLevel = 1;
        public Price price;
    }
}
