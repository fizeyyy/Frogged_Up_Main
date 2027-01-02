using UnityEditor;
using UnityEngine;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// Builds the PLACEHOLDER meshes of the 3D version, modelled after the original sprites and the pictures in Assets/Referance. Rebuilding replaces only
    /// the meshes in Art/Meshes; prefabs keep their settings.
    /// </summary>
    public static class PlaceholderArt
    {
        private const string Folder = "Assets/FrogGame3D/Art/Meshes/";

        internal static readonly Color Green = Hex("6FBF3F"), Belly = Hex("E4F2B0"), White = Hex("FFFFFF"), Black = Hex("14141C"),
            Blush = Hex("F08A80"), Cape = Hex("E8382E"), DarkCape = Hex("B4232B"), Steel = Hex("D5E1EA"), DarkSteel = Hex("6B7685"),
            Pad = Hex("58A83E"), PadLight = Hex("7CC653"), Petal = Hex("FFB3D1"), PetalCore = Hex("FFD75E"),
            Reed = Hex("4F9440"), Cattail = Hex("8A5A34"), Stone = Hex("8E98A6"), StoneLight = Hex("ABB5C0"), Moss = Hex("6FAE4B"),
            Gold = Hex("FFC93C"), Tongue = Hex("FF7A93");

        [MenuItem("Frogged Up 3D/Rebuild Placeholder Meshes")]
        public static void Build()
        {
            BuildHero();
            BuildStars();
            BugArt.Build();
            BossArt.Build();
            GardenArt.Build();
            BuildProps();
            BuildHelpers();
            BuildShots();
            BuildIconShapes();
            HatArt.Build();
            HeroLookArt.Build();
            AssetDatabase.SaveAssets();
        }

        /// <summary>The head of the main frog, the same at every rank.</summary>
        internal static void AddHead(MeshSculptor body)
        {
            body.Ball(new Vector3(0, 1.17f, 0.04f), new Vector3(0.56f, 0.36f, 0.46f), Green, default, 18)
                .Ball(new Vector3(0, 1.06f, 0.47f), new Vector3(0.24f, 0.022f, 0.05f), Black);
            foreach (float side in new[] { -1f, 1f })
                body.Ball(new Vector3(side * 0.3f, 1.47f, 0.1f), new Vector3(0.21f, 0.21f, 0.2f), Green)
                    .Ball(new Vector3(side * 0.31f, 1.51f, 0.2f), new Vector3(0.155f, 0.16f, 0.14f), White)
                    .Ball(new Vector3(side * 0.3f, 1.54f, 0.31f), new Vector3(0.085f, 0.095f, 0.06f), Black)
                    .Ball(new Vector3(side * 0.4f, 1.12f, 0.36f), new Vector3(0.09f, 0.055f, 0.05f), Blush);
        }

        private static void BuildHero()
        {
            var body = new MeshSculptor()
                .Ball(new Vector3(0, 0.55f, 0), new Vector3(0.36f, 0.4f, 0.32f), Green)
                .Ball(new Vector3(0, 0.53f, 0.09f), new Vector3(0.27f, 0.32f, 0.26f), Belly)
                .Ball(new Vector3(0, 0.9f, 0), new Vector3(0.4f, 0.12f, 0.36f), Cape);
            AddHead(body);
            Save(body, "Hero_Body");

            // Limbs and cape start at their joint, so they can simply be rotated.
            foreach (float side in new[] { -1f, 1f })
            {
                var leg = new MeshSculptor()
                    .Stick(Vector3.zero, new Vector3(side * 0.04f, -0.24f, 0), 0.12f, 0.09f, Green)
                    .Ball(new Vector3(side * 0.06f, -0.27f, 0.1f), new Vector3(0.13f, 0.055f, 0.2f), Green);
                Save(leg, side < 0 ? "Hero_LeftLeg" : "Hero_RightLeg");
            }
            Save(new MeshSculptor().Stick(Vector3.zero, new Vector3(-0.16f, -0.26f, 0.06f), 0.09f, 0.08f, Green)
                .Ball(new Vector3(-0.18f, -0.3f, 0.07f), Vector3.one * 0.1f, Green), "Hero_LeftArm");

            Vector3 hand = new Vector3(0.24f, -0.12f, 0.24f), up = new Vector3(0.7f, 0.6f, 0.55f).normalized;
            Quaternion grip = Quaternion.FromToRotation(Vector3.up, up);
            var blade = new[] { new Vector2(0, 0), new Vector2(0.095f, 0.02f), new Vector2(0.095f, 0.95f), new Vector2(0, 1.18f) };
            var guard = new[] { new Vector2(0, -0.035f), new Vector2(1, -0.03f), new Vector2(1, 0.03f), new Vector2(0, 0.035f) };
            Save(new MeshSculptor().Stick(Vector3.zero, hand, 0.09f, 0.08f, Green).Ball(hand, Vector3.one * 0.11f, Green)
                .Stick(hand - up * 0.14f, hand + up * 0.14f, 0.04f, 0.04f, DarkSteel).Ball(hand - up * 0.18f, Vector3.one * 0.06f, DarkSteel)
                .Lathe(guard, Matrix4x4.TRS(hand + up * 0.15f, grip, new Vector3(0.2f, 1, 0.07f)), DarkSteel, 8)
                .Lathe(blade, Matrix4x4.TRS(hand + up * 0.18f, grip, new Vector3(1, 1, 0.4f)), Steel, 8), "Hero_SwordArm");

            var cape = new[] { new Vector2(0, -0.76f), new Vector2(0.5f, -0.74f), new Vector2(0.42f, -0.4f), new Vector2(0.3f, 0), new Vector2(0, 0.03f) };
            Save(new MeshSculptor().Lathe(cape, Matrix4x4.TRS(new Vector3(0, 0, -0.08f), Quaternion.Euler(8, 0, 0), new Vector3(1, 1, 0.2f)), Cape, 16)
                .Ball(new Vector3(0.14f, -0.42f, -0.2f), new Vector3(0.025f, 0.22f, 0.02f), DarkCape)
                .Ball(new Vector3(-0.14f, -0.46f, -0.2f), new Vector3(0.025f, 0.2f, 0.02f), DarkCape), "Hero_Cape");
        }

        private static void Star(MeshSculptor shape, Vector3 center, float size, Color color, Quaternion turn)
        {
            for (int i = 0; i < 5; i++)
                shape.Stick(center, center + turn * Quaternion.Euler(0, i * 72, 0) * Vector3.forward * size, size * 0.42f, size * 0.05f, color, 5);
        }

        private static void BuildStars()
        {
            var stars = new MeshSculptor();
            for (int i = 0; i < 3; i++) Star(stars, Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.9f, 0.32f, Hex("FFE15A"), Quaternion.identity);
            Save(stars, "StunStars");
        }

        /// <summary>A sitting frog, shared by all helpers. Its mouth is a separate mesh that opens during attacks.</summary>
        private static MeshSculptor HelperBody(Color skin, Color belly, bool angry)
        {
            var frog = new MeshSculptor { DetailScale = 0.85f }
                .Ball(new Vector3(0, 0.36f, -0.05f), new Vector3(0.36f, 0.34f, 0.36f), skin)
                .Ball(new Vector3(0, 0.34f, 0.08f), new Vector3(0.26f, 0.27f, 0.27f), belly)
                .Ball(new Vector3(0, 0.78f, 0.06f), new Vector3(0.5f, 0.33f, 0.41f), skin, default, 16);
            if (!angry) frog.Ball(new Vector3(0, 0.7f, 0.44f), new Vector3(0.22f, 0.02f, 0.04f), Black, default, 8);
            foreach (float side in new[] { -1f, 1f })
            {
                frog.Ball(new Vector3(side * 0.27f, 1.05f, 0.1f), new Vector3(0.19f, 0.19f, 0.18f), skin)
                    .Ball(new Vector3(side * 0.28f, 1.08f, 0.19f), new Vector3(0.14f, 0.145f, 0.125f), White)
                    .Ball(new Vector3(side * 0.27f, 1.11f, 0.29f), new Vector3(0.075f, 0.085f, 0.05f), Black, default, 8)
                    .Ball(new Vector3(side * 0.37f, 0.75f, 0.34f), new Vector3(0.075f, 0.045f, 0.04f), Blush, default, 8)
                    .Ball(new Vector3(side * 0.36f, 0.22f, -0.08f), new Vector3(0.17f, 0.2f, 0.27f), skin, new Vector3(0, side * 15, 0))
                    .Ball(new Vector3(side * 0.42f, 0.05f, 0.14f), new Vector3(0.12f, 0.045f, 0.2f), skin, new Vector3(0, side * 25, 0), 8)
                    .Stick(new Vector3(side * 0.2f, 0.36f, 0.2f), new Vector3(side * 0.18f, 0.06f, 0.34f), 0.075f, 0.065f, skin)
                    .Ball(new Vector3(side * 0.18f, 0.04f, 0.4f), new Vector3(0.09f, 0.04f, 0.12f), skin, default, 8);
                if (angry)
                    frog.Ball(new Vector3(side * 0.25f, 1.22f, 0.26f), new Vector3(0.17f, 0.04f, 0.06f), Black, new Vector3(20, 0, side * 24), 8)
                        .Ball(new Vector3(side * 0.13f, 0.66f, 0.45f), new Vector3(0.035f, 0.075f, 0.03f), White, default, 6);
            }
            return frog;
        }

        private static void Crown(MeshSculptor frog, float radius, float height, float bottom, Color gem, float z = 0.02f)
        {
            var band = new[] { new Vector2(radius * 0.9f, bottom), new Vector2(radius, bottom + height * 0.45f), new Vector2(radius * 0.8f, bottom + height * 0.45f), new Vector2(0, bottom + height * 0.3f) };
            frog.Lathe(band, Matrix4x4.Translate(new Vector3(0, 0, z)), Gold, 12);
            for (int i = 0; i < 5; i++)
            {
                Vector3 foot = Quaternion.Euler(0, i * 72, 0) * Vector3.forward * radius * 0.92f + new Vector3(0, bottom + height * 0.35f, z);
                frog.Stick(foot, foot + new Vector3(0, height * 0.6f, 0) + (foot - new Vector3(0, foot.y, z)) * 0.15f, radius * 0.3f, 0.015f, Gold, 6);
            }
            frog.Ball(new Vector3(0, bottom + height * 0.25f, radius + z), Vector3.one * radius * 0.25f, gem, default, 7);
        }

        private static void BuildHelpers()
        {
            Color blue = Hex("3E97DC"), red = Hex("E5463C"), yellow = Hex("F7C531"), purple = Hex("9A63CC"), darkPurple = Hex("6B3FA0"), band = Hex("E8382E");
            Save(HelperBody(Hex("7CCB4A"), Belly, false), "Helper_Common");

            var speed = HelperBody(blue, Hex("CFE9F8"), false);
            var ribbon = new[] { new Vector2(0.985f, -0.055f), new Vector2(1.03f, -0.03f), new Vector2(1.03f, 0.03f), new Vector2(0.985f, 0.055f) };
            speed.Lathe(ribbon, Matrix4x4.TRS(new Vector3(0, 1.21f, 0.08f), Quaternion.Euler(-10, 0, 0), new Vector3(0.45f, 1.4f, 0.27f)), band, 18)
                .Ball(new Vector3(0, 1.16f, -0.21f), Vector3.one * 0.08f, band, default, 8)
                .Ball(new Vector3(0.14f, 1.2f, -0.39f), new Vector3(0.06f, 0.025f, 0.2f), band, new Vector3(-15, -35, 0), 8)
                .Ball(new Vector3(-0.1f, 1.09f, -0.4f), new Vector3(0.06f, 0.025f, 0.2f), band, new Vector3(20, 25, 0), 8);
            Save(speed, "Helper_Speed");

            var rage = HelperBody(red, Hex("FFB9A0"), true);
            Crown(rage, 0.15f, 0.26f, 1.08f, Hex("FFFFFF"));
            Save(rage, "Helper_Rage");

            var golden = HelperBody(yellow, Hex("FFF1B8"), false);
            Crown(golden, 0.24f, 0.4f, 1.07f, Hex("D8263A"));
            Save(golden, "Helper_Golden");

            var magic = HelperBody(purple, Hex("E6D3F5"), false);
            var brim = new[] { new Vector2(0, -0.02f), new Vector2(0.62f, -0.03f), new Vector2(0.62f, 0.02f), new Vector2(0, 0.04f) };
            Matrix4x4 hat = Matrix4x4.TRS(new Vector3(0, 1.13f, -0.06f), Quaternion.Euler(-14, 0, 0), Vector3.one);
            var cone = new[] { new Vector2(0.33f, 0), new Vector2(0.24f, 0.24f), new Vector2(0.13f, 0.5f), new Vector2(0, 0.62f) };
            var trim = new[] { new Vector2(0.335f, 0.02f), new Vector2(0.35f, 0.05f), new Vector2(0.32f, 0.12f), new Vector2(0.29f, 0.13f) };
            magic.Lathe(brim, hat, darkPurple, 16).Lathe(cone, hat, darkPurple, 14).Lathe(trim, hat, Gold, 14)
                .Stick(hat.MultiplyPoint3x4(new Vector3(0, 0.55f, 0)), hat.MultiplyPoint3x4(new Vector3(0.24f, 0.62f, -0.12f)), 0.07f, 0.02f, darkPurple, 7)
                .Ball(hat.MultiplyPoint3x4(new Vector3(0, 0.27f, 0.22f)), new Vector3(0.08f, 0.08f, 0.03f), Hex("FFE15A"), default, 5);
            Save(magic, "Helper_Magic");

            Save(new MeshSculptor().Ball(Vector3.zero, new Vector3(0.22f, 0.15f, 0.07f), Black, default, 10)
                .Ball(new Vector3(0, -0.05f, 0.03f), new Vector3(0.13f, 0.07f, 0.06f), Tongue, default, 8), "Helper_Mouth");
        }

        /// <summary>Shapes that are only photographed for card icons, and the swarm's bubble.</summary>
        private static void BuildIconShapes()
        {
            MeshSculptor Sword(MeshSculptor shape, Vector3 center, float angle, float size)
            {
                var blade = new[] { new Vector2(0, 0), new Vector2(0.12f, 0.02f), new Vector2(0.12f, 0.75f), new Vector2(0, 0.98f) };
                Quaternion turn = Quaternion.Euler(0, angle, 0) * Quaternion.Euler(90, 0, 0);
                Matrix4x4 place = Matrix4x4.TRS(center, turn, Vector3.one * size);
                return shape.Lathe(blade, place * Matrix4x4.Scale(new Vector3(1, 1, 0.45f)), Steel, 8)
                    .Stick(place.MultiplyPoint3x4(new Vector3(-0.2f, 0, 0)), place.MultiplyPoint3x4(new Vector3(0.2f, 0, 0)), 0.05f * size, 0.05f * size, DarkSteel)
                    .Stick(place.MultiplyPoint3x4(Vector3.zero), place.MultiplyPoint3x4(new Vector3(0, -0.25f, 0)), 0.045f * size, 0.045f * size, Cattail);
            }
            var blades = new MeshSculptor();
            for (int i = 0; i < 3; i++) Sword(blades, Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.18f, i * 120 + 25, 0.8f);
            Save(blades, "Icon_Blades");
            Save(Sword(new MeshSculptor(), new Vector3(-0.25f, 0, -0.25f), 45, 1), "Icon_Sword");

            var horn = new[] { new Vector2(0.05f, 0), new Vector2(0.09f, 0.35f), new Vector2(0.17f, 0.6f), new Vector2(0.36f, 0.82f), new Vector2(0.38f, 0.86f), new Vector2(0.3f, 0.84f), new Vector2(0, 0.5f) };
            Matrix4x4 side = Matrix4x4.TRS(new Vector3(-0.45f, 0, -0.2f), Quaternion.Euler(0, 65, 0) * Quaternion.Euler(90, 0, 0), Vector3.one);
            var shout = new MeshSculptor().Lathe(horn, side, Gold, 14);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 ray = Quaternion.Euler(0, 65 + i * 32, 0) * Vector3.forward, start = new Vector3(-0.05f, 0, 0) + ray * 0.5f;
                shout.Stick(start, start + ray * 0.24f, 0.05f, 0.03f, Hex("FF6A55"), 6);
            }
            Save(shout, "Icon_Horn");
            Save(new MeshSculptor().Ball(Vector3.zero, Vector3.one * 0.5f, White, default, 16), "Bubble");
        }

        private static void BuildShots()
        {
            Save(new MeshSculptor().Lathe(new[] { new Vector2(1, 0), new Vector2(1, 1) }, Matrix4x4.identity, Tongue, 8), "Tongue_Segment");
            Save(new MeshSculptor().Ball(Vector3.zero, Vector3.one, Tongue, default, 10), "Tongue_Tip");

            var shuriken = new MeshSculptor();
            for (int i = 0; i < 4; i++)
            {
                Vector3 outwards = Quaternion.Euler(0, i * 90, 0) * Vector3.forward, sideways = Quaternion.Euler(0, 35, 0) * outwards;
                shuriken.Stick(outwards * 0.08f, outwards * 0.24f + sideways * 0.22f, 0.12f, 0.015f, i % 2 == 0 ? Steel : DarkSteel, 6);
            }
            Save(shuriken.Ball(Vector3.zero, new Vector3(0.12f, 0.1f, 0.12f), DarkSteel, default, 8), "Shuriken");

            Save(new MeshSculptor().Ball(Vector3.zero, Vector3.one * 0.32f, Hex("33333F"))
                .Stick(new Vector3(0, 0.28f, 0), new Vector3(0, 0.38f, 0), 0.1f, 0.1f, DarkSteel)
                .Stick(new Vector3(0, 0.38f, 0), new Vector3(0.1f, 0.55f, 0), 0.03f, 0.025f, Hex("C9A46B"), 5)
                .Ball(new Vector3(0.11f, 0.58f, 0), Vector3.one * 0.08f, Hex("FFB02E"), default, 7), "Bomb");
            var orb = new MeshSculptor().Ball(Vector3.zero, Vector3.one * 0.2f, Hex("D9F8FF"));
            for (int i = 0; i < 6; i++)
            {
                Vector3 outwards = i < 4 ? Quaternion.Euler(0, i * 90, 0) * Vector3.forward : i == 4 ? Vector3.up : Vector3.down;
                orb.Stick(outwards * 0.12f, outwards * 0.38f, 0.09f, 0.01f, Hex("8FE3FF"), 5);
            }
            Save(orb, "FrostOrb");
            Save(new MeshSculptor().Ball(Vector3.zero, Vector3.one * 0.19f, Hex("A855F0"), default, 8)
                .Ball(new Vector3(0, 0.12f, -0.07f), Vector3.one * 0.075f, Hex("F1DCFF"), default, 6), "Pearl");
            var coin = new[] { new Vector2(0, -0.04f), new Vector2(0.2f, -0.04f), new Vector2(0.23f, 0), new Vector2(0.2f, 0.04f), new Vector2(0, 0.04f) };
            Save(new MeshSculptor().Lathe(coin, Matrix4x4.Rotate(Quaternion.Euler(70, 0, 0)), Gold, 14)
                .Ball(Vector3.zero, new Vector3(0.09f, 0.055f, 0.09f), Hex("E09A1B"), new Vector3(70, 0, 0), 8), "Coin");
        }

        private static void BuildProps()
        {
            var disc = new[] { new Vector2(0, 0), new Vector2(0.97f, 0.005f), new Vector2(1, 0.04f), new Vector2(0.94f, 0.06f), new Vector2(0, 0.045f) };
            var top = new[] { new Vector2(0.72f, 0.05f), new Vector2(0.7f, 0.066f), new Vector2(0, 0.075f) };
            Save(new MeshSculptor().Lathe(disc, Matrix4x4.identity, Pad, 26, 325)
                .Lathe(top, Matrix4x4.identity, PadLight, 22, 325), "LilyPad");

            var flower = new MeshSculptor().Ball(new Vector3(0, 0.16f, 0), new Vector3(0.12f, 0.09f, 0.12f), PetalCore);
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 7; i++)
            {
                float yaw = i * 360f / 7 + ring * 25;
                Vector3 outwards = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                flower.Ball(outwards * (0.26f - ring * 0.1f) + Vector3.up * (0.1f + ring * 0.09f), new Vector3(0.09f, 0.03f, 0.2f),
                    Color.Lerp(Petal, White, ring * 0.5f), new Vector3(-25 - ring * 25, yaw, 0), 8);
            }
            Save(flower, "LilyFlower");

            var reeds = new MeshSculptor();
            for (int i = 0; i < 6; i++)
            {
                Vector3 foot = Quaternion.Euler(0, i * 67, 0) * Vector3.forward * (0.12f + 0.07f * i);
                Vector3 tip = foot * 1.7f + Vector3.up * (1.5f + (i * 37 % 10) * 0.11f);
                reeds.Stick(foot, tip, 0.045f, 0.02f, Reed, 6);
                if (i % 2 == 0) reeds.Ball(tip, new Vector3(0.09f, 0.26f, 0.09f), Cattail, default, 8);
            }
            Save(reeds, "Reeds");

            Save(new MeshSculptor().Ball(new Vector3(0, 0.25f, 0), new Vector3(0.95f, 0.6f, 0.75f), Stone, new Vector3(0, 20, 6), 9)
                .Ball(new Vector3(0.75f, 0.12f, 0.25f), new Vector3(0.5f, 0.36f, 0.45f), StoneLight, new Vector3(0, 50, 0), 8)
                .Ball(new Vector3(-0.1f, 0.66f, 0), new Vector3(0.55f, 0.2f, 0.45f), Moss, new Vector3(0, 0, 6), 9), "Rock");
        }

        /// <summary>Overwrites the mesh in place, so prefabs keep their reference.</summary>
        internal static void Save(MeshSculptor sculptor, string name)
        {
            string path = Folder + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = name };
            sculptor.Fill(mesh);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }

        internal static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }
    }
}
