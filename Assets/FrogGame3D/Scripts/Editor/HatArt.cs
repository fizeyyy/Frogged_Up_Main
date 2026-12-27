using UnityEngine;
using static FroggedUp.EditorTools.PlaceholderArt;

namespace FroggedUp.EditorTools
{
    /// <summary>Hats for the main frog. Modelled in the space of its body, so they need no offset: the head's top is at y = 1.53, the eyes reach 1.68.</summary>
    internal static class HatArt
    {
        private static readonly Color Gold = Hex("FFC93C"), DarkGold = Hex("D9921E"), Steel = Hex("C3D0DB"), DarkSteel = Hex("6B7685"), Red = Hex("E8382E");

        public static void Build()
        {
            BuildFlower();
            BuildStraw();
            BuildParty();
            BuildHeadband();
            BuildKnight();
            BuildCrown();
        }

        private static void BuildFlower()
        {
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0, 1.5f, -0.02f), Quaternion.Euler(-8, 0, 0), Vector3.one);
            var pad = new[] { new Vector2(0, 0), new Vector2(0.4f, 0.02f), new Vector2(0.42f, 0.05f), new Vector2(0, 0.06f) };
            MeshSculptor flower = new MeshSculptor().Lathe(pad, place, Hex("58A83E"), 20, 325)
                .Ball(place.MultiplyPoint3x4(new Vector3(0, 0.22f, 0)), new Vector3(0.1f, 0.08f, 0.1f), Hex("FFD75E"));
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 7; i++)
            {
                float yaw = i * 360f / 7 + ring * 25;
                Vector3 outwards = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                flower.Ball(place.MultiplyPoint3x4(outwards * (0.22f - ring * 0.08f) + Vector3.up * (0.16f + ring * 0.08f)), new Vector3(0.08f, 0.03f, 0.17f),
                    Color.Lerp(Hex("FF8FBF"), Color.white, ring * 0.5f), new Vector3(-25 - ring * 25, yaw, 0), 8);
            }
            Save(flower, "Hat_Flower");
        }

        private static void BuildStraw()
        {
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0.03f, 1.62f, -0.2f), Quaternion.Euler(-27, 0, -7), new Vector3(1.05f, 1, 1));
            var brim = new[] { new Vector2(0, 0), new Vector2(0.4f, 0.02f), new Vector2(0.6f, -0.03f), new Vector2(0.62f, 0), new Vector2(0.4f, 0.07f), new Vector2(0, 0.08f) };
            var top = new[] { new Vector2(0.36f, 0.04f), new Vector2(0.34f, 0.24f), new Vector2(0.25f, 0.34f), new Vector2(0, 0.37f) };
            var ribbon = new[] { new Vector2(0.34f, 0.05f), new Vector2(0.385f, 0.06f), new Vector2(0.37f, 0.15f), new Vector2(0.33f, 0.16f) };
            Save(new MeshSculptor().Lathe(brim, place, Hex("F0CE74"), 24).Lathe(top, place, Hex("F6DB8C"), 20).Lathe(ribbon, place, Red, 20), "Hat_Straw");
        }

        private static void BuildParty()
        {
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0, 1.48f, -0.02f), Quaternion.Euler(-6, 0, -7), Vector3.one);
            var party = new MeshSculptor();
            Color[] stripes = { Hex("F2559A"), Hex("FFE15A"), Hex("3FB8E8"), Hex("F2559A") };
            for (int i = 0; i < stripes.Length; i++)
            {
                float low = i / 4f, high = (i + 1) / 4f;
                party.Lathe(new[] { new Vector2(0.27f * (1 - low), low * 0.72f), new Vector2(Mathf.Max(0.01f, 0.27f * (1 - high)), high * 0.72f) }, place, stripes[i], 16);
            }
            Save(party.Ball(place.MultiplyPoint3x4(new Vector3(0, 0.74f, 0)), Vector3.one * 0.1f, Color.white), "Hat_Party");
        }

        private static void BuildHeadband()
        {
            Color cloth = Hex("2B3A67");
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0, 1.27f, 0.04f), Quaternion.Euler(-4, 0, 0), new Vector3(1.25f, 1, 1.04f));
            var band = new[] { new Vector2(0.43f, 0), new Vector2(0.47f, 0.01f), new Vector2(0.45f, 0.1f), new Vector2(0.41f, 0.11f) };
            var knot = new Vector3(0, 1.36f, -0.46f);
            Save(new MeshSculptor().Lathe(band, place, cloth, 28)
                .Ball(new Vector3(0, 1.29f, 0.52f), new Vector3(0.2f, 0.065f, 0.03f), Steel, new Vector3(-10, 0, 0))
                .Ball(knot, new Vector3(0.09f, 0.08f, 0.07f), cloth)
                .Ball(knot + new Vector3(0.14f, -0.17f, -0.09f), new Vector3(0.06f, 0.24f, 0.025f), cloth, new Vector3(20, 0, 32))
                .Ball(knot + new Vector3(-0.12f, -0.2f, -0.1f), new Vector3(0.06f, 0.26f, 0.025f), cloth, new Vector3(24, 0, -22)), "Hat_Headband");
        }

        private static void BuildKnight()
        {
            var helmet = new MeshSculptor()
                .Ball(new Vector3(0, 1.28f, -0.09f), new Vector3(0.62f, 0.43f, 0.42f), Steel, default, 18)
                .Ball(new Vector3(0, 1.5f, -0.08f), new Vector3(0.07f, 0.26f, 0.4f), DarkSteel);
            foreach (float side in new[] { -1f, 1f })
                helmet.Ball(new Vector3(side * 0.6f, 1.2f, 0), new Vector3(0.07f, 0.13f, 0.13f), Gold);
            // The plume leans back.
            for (int i = 0; i < 5; i++)
                helmet.Ball(new Vector3(0, 1.8f + 0.09f * i - 0.035f * i * i, -0.08f - 0.13f * i), new Vector3(0.1f, 0.15f, 0.13f), i % 2 == 0 ? Red : Hex("B4232B"));
            Save(helmet, "Hat_Knight");
        }

        private static void BuildCrown()
        {
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0, 1.47f, -0.08f), Quaternion.Euler(-8, 0, 0), Vector3.one);
            var ring = new[] { new Vector2(0.27f, 0), new Vector2(0.32f, 0), new Vector2(0.33f, 0.2f), new Vector2(0.28f, 0.2f) };
            var rim = new[] { new Vector2(0.27f, -0.02f), new Vector2(0.35f, 0), new Vector2(0.35f, 0.05f), new Vector2(0.27f, 0.06f) };
            MeshSculptor crown = new MeshSculptor().Lathe(ring, place, Gold, 24).Lathe(rim, place, DarkGold, 24);
            for (int i = 0; i < 7; i++)
            {
                Vector3 outwards = Quaternion.Euler(0, i * 360f / 7, 0) * Vector3.forward;
                crown.Stick(place.MultiplyPoint3x4(outwards * 0.305f + Vector3.up * 0.18f), place.MultiplyPoint3x4(outwards * 0.35f + Vector3.up * 0.4f), 0.085f, 0.015f, Gold, 6)
                    .Ball(place.MultiplyPoint3x4(outwards * 0.355f + Vector3.up * 0.43f), Vector3.one * 0.04f, Hex("FFF1B8"), default, 8)
                    .Ball(place.MultiplyPoint3x4(outwards * 0.335f + Vector3.up * 0.12f), Vector3.one * 0.045f, i % 2 == 0 ? Red : Hex("3FA7F0"), default, 8);
            }
            Save(crown, "Hat_Crown");
        }
    }
}
