using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Name, icon and colour of every attack, so that numbers, bubbles and the HUD always match.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Attack Palette", fileName = "AttackPalette")]
    public class AttackPalette : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("As used in a sentence, such as: resists TONGUES.")]
            public string label;
            public Sprite icon;
            public Color color = Color.white;
        }

        [Tooltip("In the order Sword, Tongue, Shuriken, Explosion, Frost, Divine.")]
        [SerializeField] private Entry[] entries = new Entry[6];

        public string GetLabel(AttackKind kind) => entries[(int)kind].label;
        public Sprite GetIcon(AttackKind kind) => entries[(int)kind].icon;
        public Color GetColor(AttackKind kind) => entries[(int)kind].color;
    }
}
