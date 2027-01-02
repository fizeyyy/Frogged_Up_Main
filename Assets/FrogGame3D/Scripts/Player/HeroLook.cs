using UnityEngine;

namespace FroggedUp
{
    /// <summary>The model of the main frog at one rank. Skins, capes and blades from the shop colour it, and a bought hat replaces the helmet.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Hero Look", fileName = "New Hero Look")]
    public class HeroLook : ScriptableObject
    {
        [Header("Models (start at the same joints as the ones of the first look)")]
        public Mesh body;
        public Mesh cape;
        public Mesh leftArm;
        public Mesh swordArm;
        public Mesh leftLeg;
        public Mesh rightLeg;
        [Tooltip("Worn while no hat from the shop is on. Can be empty.")]
        public Mesh helmet;
        [Tooltip("Can be empty.")]
        public Mesh leftWing;
        [Tooltip("Can be empty.")]
        public Mesh rightWing;

        [Header("Colours until something from the shop is worn")]
        [Tooltip("Without a cape of its own, only a cape from the shop is shown.")]
        public bool hasCape = true;
        public Color capeColor = new Color32(0xE8, 0x38, 0x2E, 255);
        public Color capeFolds = new Color32(0xB4, 0x23, 0x2B, 255);
        [ColorUsage(false, true)] public Color blade = new Color32(0xD5, 0xE1, 0xEA, 255);

        [Header("Light on the ground")]
        [Tooltip("Black = none.")]
        [ColorUsage(false, true)] public Color glow = Color.black;
    }
}
