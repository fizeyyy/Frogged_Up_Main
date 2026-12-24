using UnityEngine;

namespace FrogGame
{
    /// <summary>Base for every data asset that is saved or looked up by a stable ID.</summary>
    public abstract class GameDataAsset : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique ID used by the save file. Filled in from the asset name when empty. Do not change it after release.")]
        [SerializeField] private string id;

        [Tooltip("Name shown to the player.")]
        public string displayName;

        [Tooltip("Description shown to the player.")]
        [TextArea(2, 4)] public string description;

        public string Id => string.IsNullOrEmpty(id) ? MakeId(name) : id;

        protected virtual void OnValidate()
        {
            // The name is still empty while the asset is being created.
            if (string.IsNullOrEmpty(name)) return;
            if (string.IsNullOrEmpty(id)) id = MakeId(name);
            if (string.IsNullOrEmpty(displayName)) displayName = name;
        }

        public static string MakeId(string source) =>
            (source ?? string.Empty).Trim().ToLowerInvariant().Replace(' ', '_');
    }

    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }

    public static class RarityExtensions
    {
        public static Color ToColor(this Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Uncommon: return new Color(0.30f, 0.72f, 0.35f);
                case Rarity.Rare: return new Color(0.22f, 0.56f, 0.93f);
                case Rarity.Epic: return new Color(0.62f, 0.36f, 0.88f);
                case Rarity.Legendary: return new Color(0.95f, 0.58f, 0.10f);
                default: return new Color(0.50f, 0.56f, 0.60f);
            }
        }
    }
}
