using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Dresses the main frog. Its colours are stored in the vertices of its meshes, so a skin is a recoloured copy of them.
    /// The copies only exist while the frog does; the meshes in the project stay untouched.
    /// </summary>
    public class HeroOutfit : MonoBehaviour
    {
        [Tooltip("Every mesh of the frog, including the sword and the cape.")]
        [SerializeField] private MeshFilter[] parts;
        [Tooltip("An empty mesh on top of the head.")]
        [SerializeField] private MeshFilter hat;

        [Header("Colours in the meshes")]
        [SerializeField] private Color body = new Color32(0x6F, 0xBF, 0x3F, 255);
        [SerializeField] private Color belly = new Color32(0xE4, 0xF2, 0xB0, 255);
        [SerializeField] private Color cloth = new Color32(0xE8, 0x38, 0x2E, 255);
        [SerializeField] private Color folds = new Color32(0xB4, 0x23, 0x2B, 255);
        [SerializeField] private Color steel = new Color32(0xD5, 0xE1, 0xEA, 255);

        private readonly List<Color> original = new List<Color>();
        private readonly List<Color> painted = new List<Color>();
        private Mesh[] sources, copies;

        public void Wear(PlayerAccount account) => Wear(account.GetWorn(CosmeticSlot.Skin), account.GetWorn(CosmeticSlot.Hat),
            account.GetWorn(CosmeticSlot.Cape), account.GetWorn(CosmeticSlot.Blade));

        public void Wear(CosmeticData skin, CosmeticData headwear, CosmeticData cape, CosmeticData blade)
        {
            hat.sharedMesh = headwear.hat;
            if (copies == null)
            {
                sources = new Mesh[parts.Length];
                copies = new Mesh[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                {
                    sources[i] = parts[i].sharedMesh;
                    parts[i].sharedMesh = copies[i] = Instantiate(sources[i]);
                }
            }
            for (int i = 0; i < parts.Length; i++)
            {
                sources[i].GetColors(original);
                painted.Clear();
                foreach (Color color in original)
                    painted.Add(Matches(color, body) ? skin.color.linear : Matches(color, belly) ? skin.secondColor.linear
                        : Matches(color, cloth) ? cape.color.linear : Matches(color, folds) ? cape.secondColor.linear
                        : Matches(color, steel) ? blade.secondColor.linear : color);
                copies[i].SetColors(painted);
            }
        }

        private static bool Matches(Color stored, Color wanted)
        {
            wanted = wanted.linear;
            return Mathf.Abs(stored.r - wanted.r) + Mathf.Abs(stored.g - wanted.g) + Mathf.Abs(stored.b - wanted.b) < 0.02f;
        }

        private void OnDestroy()
        {
            if (copies == null) return;
            foreach (Mesh copy in copies) Destroy(copy);
        }
    }
}
