using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Dresses the main frog: its rank decides the model, the shop the colours and the hat. Colours are stored in the vertices of the
    /// meshes, so a skin is a recoloured copy of them. The copies only exist while the frog does; the meshes in the project stay untouched.
    /// </summary>
    public class HeroOutfit : MonoBehaviour
    {
        private static readonly int GlowColor = Shader.PropertyToID("_Color");

        /// <summary>Top of the eyes, with the room that every mesh has around it.</summary>
        private const float BareHead = 1.88f;

        [Header("Parts of the model")]
        [SerializeField] private MeshFilter torso;
        [SerializeField] private MeshFilter back;
        [SerializeField] private MeshFilter leftArm, swordArm, leftLeg, rightLeg;
        [Tooltip("An empty mesh on top of the head.")]
        [SerializeField] private MeshFilter hat;
        [SerializeField] private MeshFilter leftWing, rightWing;
        [Tooltip("The light on the ground of the highest ranks.")]
        [SerializeField] private Renderer glow;

        [Header("Colours in the meshes")]
        [SerializeField] private Color body = new Color32(0x6F, 0xBF, 0x3F, 255);
        [SerializeField] private Color belly = new Color32(0xE4, 0xF2, 0xB0, 255);
        [SerializeField] private Color cloth = new Color32(0xE8, 0x38, 0x2E, 255);
        [SerializeField] private Color folds = new Color32(0xB4, 0x23, 0x2B, 255);
        [SerializeField] private Color steel = new Color32(0xD5, 0xE1, 0xEA, 255);

        private readonly List<Color> original = new List<Color>();
        private readonly List<Color> painted = new List<Color>();
        private MeshFilter[] parts;
        private Mesh[] sources, copies;
        private HeroLook shown;

        /// <summary>How far the hat or helmet reaches above the bare head, in units of the world.</summary>
        public float HatHeight => hat.sharedMesh == null ? 0 : Mathf.Max(0, hat.sharedMesh.bounds.max.y - BareHead) * hat.transform.lossyScale.y;

        public void Wear(PlayerAccount account) => Wear(account.Look, account.GetWorn(CosmeticSlot.Skin), account.GetWorn(CosmeticSlot.Hat),
            account.GetWorn(CosmeticSlot.Cape), account.GetWorn(CosmeticSlot.Blade));

        public void Wear(HeroLook look, CosmeticData skin, CosmeticData headwear, CosmeticData cape, CosmeticData blade)
        {
            if (look != shown) ShowModel(look);
            hat.sharedMesh = headwear.hat != null ? headwear.hat : look.helmet;
            back.gameObject.SetActive(look.hasCape || !cape.startsOwned);
            // What everybody has from the beginning takes the colours of the rank.
            Color capeColor = cape.startsOwned ? look.capeColor : cape.color, capeFolds = cape.startsOwned ? look.capeFolds : cape.secondColor;
            Color bladeColor = blade.startsOwned ? look.blade : blade.secondColor;
            for (int i = 0; i < parts.Length; i++)
            {
                sources[i].GetColors(original);
                painted.Clear();
                foreach (Color color in original)
                    painted.Add(Matches(color, body) ? skin.color.linear : Matches(color, belly) ? skin.secondColor.linear
                        : Matches(color, cloth) ? capeColor.linear : Matches(color, folds) ? capeFolds.linear
                        : Matches(color, steel) ? bladeColor.linear : color);
                copies[i].SetColors(painted);
            }
        }

        private void ShowModel(HeroLook look)
        {
            shown = look;
            DestroyCopies();
            parts = new[] { torso, back, leftArm, swordArm, leftLeg, rightLeg };
            sources = new[] { look.body, look.cape, look.leftArm, look.swordArm, look.leftLeg, look.rightLeg };
            copies = new Mesh[parts.Length];
            for (int i = 0; i < parts.Length; i++) parts[i].sharedMesh = copies[i] = Instantiate(sources[i]);
            ShowWing(leftWing, look.leftWing);
            ShowWing(rightWing, look.rightWing);
            glow.gameObject.SetActive(look.glow.maxColorComponent > 0);
            var block = new MaterialPropertyBlock();
            block.SetColor(GlowColor, look.glow);
            glow.SetPropertyBlock(block);
        }

        private static void ShowWing(MeshFilter wing, Mesh mesh)
        {
            wing.sharedMesh = mesh;
            wing.gameObject.SetActive(mesh != null);
        }

        private static bool Matches(Color stored, Color wanted)
        {
            wanted = wanted.linear;
            return Mathf.Abs(stored.r - wanted.r) + Mathf.Abs(stored.g - wanted.g) + Mathf.Abs(stored.b - wanted.b) < 0.02f;
        }

        private void OnDestroy() => DestroyCopies();

        private void DestroyCopies()
        {
            if (copies == null) return;
            foreach (Mesh copy in copies)
                // The pictures for the shop are taken outside of Play Mode.
                if (Application.isPlaying) Destroy(copy);
                else DestroyImmediate(copy);
            copies = null;
        }
    }
}
