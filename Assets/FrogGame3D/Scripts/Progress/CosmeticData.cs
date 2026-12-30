using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Where a cosmetic is worn. The save file stores the number, so add new ones at the end.</summary>
    public enum CosmeticSlot { Skin, Hat, Cape, Blade }

    /// <summary>Changes how the main frog looks, and nothing else.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Cosmetic", fileName = "New Cosmetic")]
    public class CosmeticData : GameDataAsset
    {
        [Header("Presentation")]
        public Sprite icon;
        [Tooltip("Colours the icon. Leave white for pictures that are already coloured.")]
        public Color iconColor = Color.white;
        public Rarity rarity;

        [Header("Look")]
        public CosmeticSlot slot;
        [Tooltip("Skin: the body. Cape: the cloth. Blade: the trail of a swing.")]
        public Color color = Color.white;
        [Tooltip("Skin: the belly. Cape: the folds. Blade: the sword itself.")]
        public Color secondColor = Color.white;
        [Tooltip("Only for hats. Empty = bare head.")]
        public Mesh hat;

        [Header("Shop")]
        [Tooltip("Owned from the beginning, and worn until something else is chosen. Every slot needs exactly one.")]
        public bool startsOwned;
        [Tooltip("The player level at which it can be bought. Whoever owns it already keeps it.")]
        [Min(1)] public int requiredLevel = 1;
        public Price price;
    }
}
