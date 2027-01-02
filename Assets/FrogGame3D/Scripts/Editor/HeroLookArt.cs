using UnityEngine;
using static FroggedUp.EditorTools.PlaceholderArt;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// The models of the main frog's ranks, after Assets/Referance/frog_upgrades.png. The head is always the same, so hats fit every rank.
    /// Limbs, cape and wings start at their joint. Armour must not use the exact colours that HeroOutfit repaints: Green, Belly, Cape, DarkCape and Steel.
    /// </summary>
    internal static class HeroLookArt
    {
        private static readonly Color Leather = Hex("8F5C35"), DarkLeather = Hex("5E3A22"), Linen = Hex("D8C49A"), Wood = Hex("A8743F"), LightWood = Hex("BC8950"),
            Iron = Hex("9FADBB"), LightIron = Hex("BECAD5"), DarkIron = Hex("5F6B7A"), Brass = Hex("F2B632"), DarkBrass = Hex("C07F1C"),
            Pearly = Hex("F2F5FA"), PearlShade = Hex("CBD6E6"), Sky = Hex("3FA9F5"), Ice = Hex("9BE8FF"), Royal = Hex("3C7FD0"),
            Golden = Hex("FFCB45"), PaleGold = Hex("FFE28A"), Emerald = Hex("22C45E"), LightEmerald = Hex("7DF5A2"), Plume = Hex("E0342C"), DarkPlume = Hex("AE1F26"), Ink = Hex("20222C");

        private static readonly Vector3 Hand = new Vector3(0.24f, -0.12f, 0.24f), LeftHand = new Vector3(-0.18f, -0.3f, 0.07f),
            BladeUp = new Vector3(0.7f, 0.6f, 0.55f).normalized;
        private const float DomeRadius = 0.61f, DomeHeight = 0.42f;
        private static readonly float[] Sides = { -1f, 1f };

        public static void Build()
        {
            BuildSquire();
            BuildKnight();
            BuildWinged();
            BuildLegend();
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Something that goes around the body. Points are (radius, height).</summary>
        private static MeshSculptor Around(MeshSculptor shape, Color color, params Vector2[] profile) =>
            shape.Lathe(profile, Matrix4x4.Scale(new Vector3(1, 1, 0.92f)), color, 20);

        /// <summary>A cut stone that sits on something.</summary>
        private static MeshSculptor Jewel(MeshSculptor shape, Vector3 center, Vector3 facing, float width, float height, Color rim, Color stone, Color shine)
        {
            Quaternion turn = Quaternion.LookRotation(facing);
            Vector2[] Diamond(float scale) => new[] { P(0, height) * scale, P(-width, 0) * scale, P(0, -height) * scale, P(width, 0) * scale };
            shape.Plate(Diamond(1.45f), 0.02f, Matrix4x4.TRS(center, turn, Vector3.one), rim)
                .Plate(Diamond(1), 0.045f, Matrix4x4.TRS(center + turn * V(0, 0, 0.012f), turn, Vector3.one), stone)
                .Plate(Diamond(0.4f), 0.03f, Matrix4x4.TRS(center + turn * V(-width * 0.15f, height * 0.2f, 0.035f), turn, Vector3.one), shine);
            return shape;
        }

        private static void Buckle(MeshSculptor body, float height, Color belt, Color metal)
        {
            Around(body, belt, P(0.38f, height - 0.055f), P(0.445f, height - 0.045f), P(0.445f, height + 0.045f), P(0.38f, height + 0.055f));
            body.Block(V(0, height, 0.415f), V(0.17f, 0.14f, 0.05f), 0, 0.012f, metal, metal).Block(V(0, height, 0.435f), V(0.09f, 0.07f, 0.03f), 0, 0.008f, belt, belt);
        }

        private static void Sword(MeshSculptor arm, float length, float width, Color grip, Color guard, float guardWidth, Color? gem)
        {
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, BladeUp);
            Vector3 At(float x, float y, float z = 0) => Hand + turn * V(x, y, z);
            var blade = new[] { P(0, 0), P(width, 0.02f), P(width * 1.05f, length * 0.78f), P(0, length) };
            arm.Stick(At(0, -0.16f), At(0, 0.15f), 0.04f, 0.04f, grip).Ball(At(0, -0.2f), Vector3.one * 0.065f, guard, default, 8)
                .Lathe(blade, Matrix4x4.TRS(At(0, 0.18f), turn, new Vector3(1, 1, 0.38f)), Steel, 8);
            // The guard bends towards the tip.
            foreach (float side in Sides)
                arm.Bend(0.055f, 0.03f, guard, At(0, 0.16f), At(side * guardWidth * 0.6f, 0.16f), At(side * guardWidth, 0.23f)).Ball(At(side * guardWidth, 0.24f), Vector3.one * 0.042f, guard, default, 7);
            if (gem != null)
                foreach (float side in Sides) arm.Ball(At(0, 0.17f, side * 0.05f), V(0.05f, 0.065f, 0.03f), gem.Value, turn.eulerAngles, 7);
        }

        private static readonly Vector3 ShieldPlace = new Vector3(-0.27f, -0.24f, 0.19f);
        private static readonly Quaternion ShieldTurn = Quaternion.LookRotation(new Vector3(-0.45f, 0.08f, 0.85f));

        private static void RoundShield(MeshSculptor arm, float radius, Color face, Color ring, Color boss)
        {
            Matrix4x4 place = Matrix4x4.TRS(ShieldPlace, ShieldTurn * Quaternion.Euler(90, 0, 0), Vector3.one);
            arm.Lathe(new[] { P(0, -0.02f), P(radius, -0.02f), P(radius, 0.02f), P(0, 0.055f) }, place, face, 20)
                .Lathe(new[] { P(radius * 0.86f, -0.03f), P(radius * 1.05f, -0.03f), P(radius * 1.05f, 0.04f), P(radius * 0.86f, 0.05f) }, place, ring, 20)
                .Ball(place.MultiplyPoint3x4(V(0, 0.05f, 0)), V(0.085f, 0.085f, 0.05f), boss, ShieldTurn.eulerAngles, 10);
            for (int i = 0; i < 8; i++)
                arm.Ball(place.MultiplyPoint3x4(Quaternion.Euler(0, i * 45, 0) * V(radius * 0.95f, 0.05f, 0)), Vector3.one * 0.02f, boss, default, 5);
        }

        /// <summary>A small frog face as a coat of arms.</summary>
        private static void Emblem(MeshSculptor shape, Vector3 center, Quaternion turn, float size, Color color)
        {
            shape.Ball(center, V(1, 0.75f, 0.2f) * size, color, turn.eulerAngles, 10);
            foreach (float side in Sides)
                shape.Ball(center + turn * V(side * 0.6f, 0.65f, 0.02f) * size, V(0.42f, 0.42f, 0.22f) * size, color, turn.eulerAngles, 8)
                    .Ball(center + turn * V(side * 0.6f, 0.68f, 0.2f) * size, V(0.18f, 0.2f, 0.1f) * size, Ink, turn.eulerAngles, 6);
        }

        /// <summary>The top of a helmet, open below the brow so that the face stays free.</summary>
        private static MeshSculptor Dome(Color color)
        {
            const int Rings = 9;
            var profile = new Vector2[Rings + 1];
            for (int i = 0; i <= Rings; i++)
            {
                float angle = Mathf.PI / 2 * i / Rings;
                profile[i] = i == Rings ? P(0, DomeHeight) : P(DomeRadius * Mathf.Cos(angle), DomeHeight * Mathf.Sin(angle));
            }
            return new MeshSculptor().Lathe(profile, Brow, color, 28);
        }

        /// <summary>A band over the helmet from front to back.</summary>
        private static void Ridge(MeshSculptor helmet, Color color)
        {
            const int Steps = 14;
            var points = new Vector3[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float angle = Mathf.PI * i / Steps;
                points[i] = Brow.MultiplyPoint3x4(V(0, DomeHeight * Mathf.Sin(angle), DomeRadius * Mathf.Cos(angle)));
            }
            helmet.Bend(0.045f, 0.045f, color, points);
        }

        /// <summary>The edge of a helmet: over the eyes in front, down to the neck behind.</summary>
        private static readonly Matrix4x4 Brow = Matrix4x4.TRS(new Vector3(0, 1.47f, -0.09f), Quaternion.Euler(-28, 0, 0), new Vector3(1, 1, 0.8f));

        private static void Edge(MeshSculptor helmet, Color color, float radius = 0.63f, float height = 0.055f) =>
            helmet.Lathe(new[] { P(radius - 0.08f, -height), P(radius, -height), P(radius + 0.01f, height), P(radius - 0.09f, height) }, Brow, color, 28);

        private static void CheekGuards(MeshSculptor helmet, Color color, Color rim)
        {
            foreach (float side in Sides)
                helmet.Ball(V(side * 0.555f, 1.14f, -0.04f), V(0.06f, 0.28f, 0.24f), rim, new Vector3(0, 0, side * -6), 12)
                    .Ball(V(side * 0.575f, 1.14f, -0.04f), V(0.06f, 0.23f, 0.19f), color, new Vector3(0, 0, side * -6), 12);
        }

        private static void Feather(MeshSculptor shape, Vector3 root, Vector3 tip, float width, Color color, Vector3 flat)
        {
            Vector3 along = tip - root;
            float length = along.magnitude;
            var outline = new[] { P(-width * 0.35f, 0), P(-width, length * 0.45f), P(-width * 0.75f, length * 0.85f), P(0, length), P(width * 0.75f, length * 0.85f), P(width, length * 0.45f), P(width * 0.35f, 0) };
            shape.Plate(outline, 0.022f, Matrix4x4.TRS(root, Quaternion.LookRotation(flat, along), Vector3.one), color);
        }

        private static MeshSculptor Wing(float side, float size, Color light, Color shade, Color bone)
        {
            var wing = new MeshSculptor();
            Vector3 elbow = V(side * 0.42f, 0.42f, -0.12f) * size, wrist = V(side * 0.86f, 0.62f, -0.16f) * size;
            const int Long = 8, Short = 7;
            for (int i = 0; i < Long; i++)
            {
                float t = i / (Long - 1f);
                Vector3 root = t < 0.5f ? Vector3.Lerp(V(side * 0.08f, 0.05f, -0.04f) * size, elbow, t * 2) : Vector3.Lerp(elbow, wrist, t * 2 - 1);
                // From hanging down beside the body to pointing up and out.
                float angle = Mathf.Lerp(-72, 38, t * t * 0.6f + t * 0.4f) * Mathf.Deg2Rad, length = Mathf.Lerp(0.42f, 0.72f, Mathf.Sin(t * Mathf.PI * 0.75f)) * size;
                Feather(wing, root + V(0, 0, -0.012f * i), root + V(side * Mathf.Cos(angle), Mathf.Sin(angle), -0.1f) * length, 0.1f * size, i % 2 == 0 ? shade : Color.Lerp(shade, light, 0.5f), Vector3.forward);
            }
            for (int i = 0; i < Short; i++)
            {
                float t = i / (Short - 1f);
                Vector3 root = t < 0.5f ? Vector3.Lerp(V(side * 0.06f, 0.06f, 0.01f) * size, elbow, t * 2) : Vector3.Lerp(elbow, wrist, t * 2 - 1);
                float angle = Mathf.Lerp(-66, 40, t) * Mathf.Deg2Rad;
                Vector3 direction = V(side * Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.36f * size;
                Feather(wing, root + V(0, 0, 0.035f), root + V(0, 0, 0.035f) + direction, 0.085f * size, light, Vector3.forward);
                Feather(wing, root + V(0, 0, -0.13f), root + V(0, 0, -0.13f) + direction, 0.085f * size, light, Vector3.forward);
            }
            return wing.Bend(0.075f * size, 0.055f * size, bone, Vector3.zero, elbow, wrist);
        }

        private static void Boots(string name, Color shin, Color knee, Color boot, Color? stone, Color? wing)
        {
            foreach (float side in Sides)
            {
                var leg = new MeshSculptor().Stick(Vector3.zero, V(side * 0.04f, -0.24f, 0), 0.135f, 0.12f, shin)
                    .Ball(V(side * 0.02f, -0.07f, 0.09f), V(0.1f, 0.09f, 0.07f), knee, default, 8)
                    .Ball(V(side * 0.06f, -0.26f, 0.09f), V(0.145f, 0.07f, 0.21f), boot)
                    .Ball(V(side * 0.06f, -0.25f, 0.24f), V(0.1f, 0.055f, 0.08f), knee, default, 8);
                if (stone != null) leg.Ball(V(side * 0.02f, -0.07f, 0.16f), V(0.04f, 0.05f, 0.025f), stone.Value, default, 6);
                if (wing != null)
                    for (int i = 0; i < 3; i++)
                        Feather(leg, V(side * 0.13f, -0.2f + i * 0.04f, -0.02f), V(side * (0.24f + i * 0.02f), -0.12f + i * 0.09f, -0.18f), 0.04f, wing.Value, Vector3.right);
                Save(leg, name + (side < 0 ? "_LeftLeg" : "_RightLeg"));
            }
        }

        /// <summary>Plates that hang from the belt, with a strip of cloth in the middle.</summary>
        private static void Skirt(MeshSculptor body, Color plate, Color rim, Color cloth, Color clothRim)
        {
            for (int i = 0; i < 6; i++)
            {
                float yaw = 42 + i * 55.2f;
                Quaternion turn = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-16, 0, 0);
                Vector3 center = Quaternion.Euler(0, yaw, 0) * V(0, 0.32f, 0.42f);
                body.Plate(new[] { P(-0.17f, 0.13f), P(-0.19f, -0.1f), P(0, -0.17f), P(0.19f, -0.1f), P(0.17f, 0.13f) }, 0.035f, Matrix4x4.TRS(center, turn, Vector3.one), rim)
                    .Plate(new[] { P(-0.13f, 0.12f), P(-0.15f, -0.07f), P(0, -0.12f), P(0.15f, -0.07f), P(0.13f, 0.12f) }, 0.035f, Matrix4x4.TRS(center + turn * V(0, 0, 0.018f), turn, Vector3.one), plate);
            }
            Quaternion front = Quaternion.Euler(-7, 0, 0);
            body.Plate(new[] { P(-0.13f, 0.17f), P(-0.15f, -0.16f), P(0, -0.24f), P(0.15f, -0.16f), P(0.13f, 0.17f) }, 0.025f, Matrix4x4.TRS(V(0, 0.32f, 0.42f), front, Vector3.one), clothRim)
                .Plate(new[] { P(-0.1f, 0.17f), P(-0.115f, -0.13f), P(0, -0.19f), P(0.115f, -0.13f), P(0.1f, 0.17f) }, 0.025f, Matrix4x4.TRS(V(0, 0.32f, 0.435f), front, Vector3.one), cloth);
        }

        private static MeshSculptor ArmourBody(Color plate, Color shade, Color collar)
        {
            var body = new MeshSculptor();
            AddHead(body);
            Around(body, shade, P(0, 0.24f), P(0.34f, 0.26f), P(0.41f, 0.42f), P(0.37f, 0.56f));
            Around(body, plate, P(0.355f, 0.5f), P(0.41f, 0.56f), P(0.425f, 0.7f), P(0.36f, 0.86f), P(0, 0.92f));
            foreach (float side in Sides) body.Ball(V(side * 0.15f, 0.7f, 0.25f), V(0.185f, 0.15f, 0.15f), plate, new Vector3(0, side * 18, 0));
            return body.Ball(V(0, 0.9f, 0), V(0.42f, 0.085f, 0.38f), collar);
        }

        private static void Pauldron(MeshSculptor arm, float side, Color plate, Color rim, float size = 1)
        {
            var euler = new Vector3(0, 0, side * -22);
            arm.Ball(V(side * 0.03f, 0.0f, 0), V(0.205f, 0.13f, 0.2f) * size, rim, euler, 12)
                .Ball(V(side * 0.03f, 0.045f, 0), V(0.19f, 0.14f, 0.185f) * size, plate, euler, 12);
        }

        private static MeshSculptor Cape(float width, float length, Color color, Color folds, Color? hem)
        {
            var place = Matrix4x4.TRS(V(0, 0, -0.08f), Quaternion.Euler(8, 0, 0), new Vector3(1, 1, 0.2f));
            var cape = new MeshSculptor().Lathe(new[] { P(0, -length), P(width, -length + 0.02f), P(width * 0.84f, -length * 0.53f), P(0.32f, 0), P(0, 0.03f) }, place, color, 18);
            if (hem != null) cape.Lathe(new[] { P(width * 0.97f, -length - 0.015f), P(width * 1.03f, -length - 0.005f), P(width * 1.01f, -length + 0.055f), P(width * 0.95f, -length + 0.06f) }, place, hem.Value, 18);
            for (int i = -1; i <= 1; i++) cape.Ball(V(i * width * 0.42f, -length * 0.58f, -0.2f - (i == 0 ? 0.035f : 0)), V(0.025f, length * 0.28f, 0.02f), folds);
            return cape;
        }

        // ---------------------------------------------------------------- the ranks

        private static void BuildSquire()
        {
            var body = new MeshSculptor();
            AddHead(body);
            Around(body, DarkLeather, P(0.28f, 0.2f), P(0.475f, 0.17f), P(0.47f, 0.215f), P(0.3f, 0.23f));
            Around(body, Leather, P(0.28f, 0.22f), P(0.465f, 0.2f), P(0.42f, 0.42f), P(0.395f, 0.54f), P(0.405f, 0.7f), P(0.34f, 0.86f), P(0, 0.92f));
            Buckle(body, 0.47f, DarkLeather, Brass);
            body.Ball(V(0, 0.88f, 0), V(0.43f, 0.085f, 0.39f), DarkLeather).Ball(V(0.33f, 0.36f, 0.27f), V(0.1f, 0.1f, 0.06f), DarkLeather, new Vector3(0, 45, 0), 8)
                .Ball(V(0.35f, 0.36f, 0.32f), Vector3.one * 0.022f, Brass, default, 6)
                .Stick(V(0, 0.55f, 0.385f), V(0, 0.8f, 0.36f), 0.016f, 0.016f, DarkLeather, 5);
            for (int i = 0; i < 3; i++)
            foreach (float side in Sides) body.Stick(V(-0.055f * side, 0.6f + i * 0.075f, 0.4f - i * 0.008f), V(0.055f * side, 0.65f + i * 0.075f, 0.395f - i * 0.008f), 0.013f, 0.013f, Linen, 5);
            Save(body, "Squire_Body");
            Save(Cape(0.5f, 0.76f, PlaceholderArt.Cape, DarkCape, null), "Squire_Cape");

            var left = new MeshSculptor().Stick(Vector3.zero, LeftHand * 0.75f, 0.12f, 0.105f, Linen).Ball(LeftHand, Vector3.one * 0.1f, Green).Ball(V(-0.02f, 0.03f, 0), V(0.16f, 0.1f, 0.16f), Leather, new Vector3(0, 0, 22));
            RoundShield(left, 0.29f, Wood, Iron, LightIron);
            Quaternion face = ShieldTurn;
            for (int i = -1; i <= 1; i++) left.Stick(ShieldPlace + face * V(i * 0.1f, -0.2f, 0.03f), ShieldPlace + face * V(i * 0.1f, 0.2f, 0.03f), 0.012f, 0.012f, i == 0 ? LightWood : DarkLeather, 5);
            Save(left, "Squire_LeftArm");
            var right = new MeshSculptor().Stick(Vector3.zero, Hand * 0.7f, 0.12f, 0.105f, Linen).Stick(Hand * 0.7f, Hand, 0.08f, 0.08f, Green).Ball(Hand, Vector3.one * 0.11f, Green)
                .Ball(V(0.02f, 0.03f, 0), V(0.16f, 0.1f, 0.16f), Leather, new Vector3(0, 0, -22));
            Sword(right, 1.2f, 0.1f, DarkLeather, DarkBrass, 0.21f, null);
            Save(right, "Squire_SwordArm");
            foreach (float side in Sides)
                Save(new MeshSculptor().Stick(Vector3.zero, V(side * 0.04f, -0.24f, 0), 0.12f, 0.09f, Green).Ball(V(side * 0.06f, -0.27f, 0.1f), V(0.13f, 0.055f, 0.2f), Green),
                    side < 0 ? "Squire_LeftLeg" : "Squire_RightLeg");

            MeshSculptor cap = Dome(Leather);
            Edge(cap, Iron);
            Ridge(cap, Iron);
            foreach (float side in Sides) cap.Ball(V(side * 0.57f, 1.2f, -0.06f), V(0.05f, 0.17f, 0.16f), DarkLeather, new Vector3(0, 0, side * -6), 10);
            for (int i = 0; i < 12; i++) cap.Ball(Brow.MultiplyPoint3x4(Quaternion.Euler(0, i * 30 + 15, 0) * V(0, 0, 0.635f)), Vector3.one * 0.026f, LightIron, default, 5);
            Feather(cap, V(0.44f, 1.56f, -0.16f), V(0.72f, 2.12f, -0.36f), 0.1f, Hex("F1E3C6"), Vector3.forward);
            Feather(cap, V(0.62f, 1.88f, -0.3f), V(0.74f, 2.16f, -0.375f), 0.075f, Leather, Vector3.forward);
            cap.Stick(V(0.42f, 1.52f, -0.15f), V(0.7f, 2.08f, -0.35f), 0.018f, 0.01f, DarkLeather, 5);
            Save(cap, "Squire_Helmet");
        }

        private static void BuildKnight()
        {
            MeshSculptor body = ArmourBody(LightIron, DarkIron, Iron);
            Skirt(body, LightIron, DarkIron, PlaceholderArt.Cape, Brass);
            Buckle(body, 0.48f, Leather, Brass);
            body.Stick(V(0, 0.58f, 0.395f), V(0, 0.82f, 0.36f), 0.014f, 0.014f, Iron, 5);
            Save(body, "Knight_Body");
            Save(Cape(0.56f, 0.8f, PlaceholderArt.Cape, DarkCape, Brass), "Knight_Cape");

            var left = new MeshSculptor().Stick(Vector3.zero, LeftHand, 0.11f, 0.105f, Iron).Ball(LeftHand, Vector3.one * 0.115f, DarkIron);
            Pauldron(left, -1, LightIron, DarkIron);
            RoundShield(left, 0.33f, LightIron, Iron, DarkIron);
            Emblem(left, ShieldPlace + ShieldTurn * V(0, -0.01f, 0.075f), ShieldTurn, 0.15f, Hex("63B53A"));
            Save(left, "Knight_LeftArm");
            var right = new MeshSculptor().Stick(Vector3.zero, Hand, 0.11f, 0.1f, Iron).Ball(Hand, Vector3.one * 0.125f, DarkIron);
            Pauldron(right, 1, LightIron, DarkIron);
            Sword(right, 1.32f, 0.115f, Leather, Brass, 0.25f, Plume);
            Save(right, "Knight_SwordArm");
            Boots("Knight", Iron, LightIron, LightIron, null, null);

            MeshSculptor helmet = Dome(LightIron);
            CheekGuards(helmet, LightIron, DarkIron);
            Edge(helmet, Iron, 0.64f, 0.05f);
            // The raised visor.
            Matrix4x4 visor = Matrix4x4.TRS(V(0, 1.56f, -0.06f), Quaternion.Euler(-24, 0, 0), new Vector3(1, 1, 0.8f)) * Matrix4x4.Rotate(Quaternion.Euler(0, -8, 0));
            helmet.Lathe(new[] { P(0.52f, -0.03f), P(0.64f, -0.02f), P(0.58f, 0.18f), P(0.46f, 0.2f) }, visor, Iron, 20, 196);
            for (int i = 0; i < 7; i++)
            {
                Quaternion turn = Quaternion.Euler(0, -54 + i * 18, 0);
                Matrix4x4 slits = Matrix4x4.TRS(V(0, 1.56f, -0.06f), Quaternion.Euler(-24, 0, 0), new Vector3(1, 1, 0.8f));
                helmet.Stick(slits.MultiplyPoint3x4(turn * V(0, 0.03f, 0.628f)), slits.MultiplyPoint3x4(turn * V(0, 0.135f, 0.6f)), 0.018f, 0.018f, Ink, 5);
            }
            foreach (float side in Sides) helmet.Ball(V(side * 0.6f, 1.5f, -0.08f), V(0.05f, 0.09f, 0.09f), Brass, default, 10);
            helmet.Stick(V(0, 1.8f, -0.24f), V(0, 1.93f, -0.26f), 0.06f, 0.045f, Brass);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 center = V(0, 2.02f + Mathf.Sin(t * 2.4f) * 0.2f - t * 0.24f, -0.24f - t * 0.6f);
                helmet.Ball(center, V(0.1f + 0.03f * Mathf.Sin(t * 3), 0.17f - t * 0.05f, 0.14f), i % 2 == 0 ? Plume : DarkPlume, new Vector3(-t * 60, 0, 0), 10);
            }
            Save(helmet, "Knight_Helmet");
        }

        private static void KiteShield(MeshSculptor arm)
        {
            Vector2[] Kite(float scale) => new[] { P(0, 0.36f) * scale, P(-0.17f, 0.3f) * scale, P(-0.29f, 0.32f) * scale, P(-0.29f, 0) * scale, P(-0.18f, -0.25f) * scale, P(0, -0.42f) * scale,
                P(0.18f, -0.25f) * scale, P(0.29f, 0) * scale, P(0.29f, 0.32f) * scale, P(0.17f, 0.3f) * scale };
            Matrix4x4 At(float z) => Matrix4x4.TRS(ShieldPlace + ShieldTurn * V(0, 0.03f, z), ShieldTurn, Vector3.one);
            arm.Plate(Kite(1.08f), 0.04f, At(0), Brass).Plate(Kite(0.9f), 0.04f, At(0.022f), Pearly);
            Quaternion turn = ShieldTurn;
            Vector3 middle = ShieldPlace + turn * V(0, 0.04f, 0.075f);
            foreach (float side in Sides)
            for (int i = 0; i < 3; i++)
                Feather(arm, middle + turn * V(side * 0.08f, -0.02f - i * 0.035f, -0.005f), middle + turn * V(side * (0.23f - i * 0.03f), 0.1f - i * 0.07f, -0.005f), 0.03f, Brass, turn * Vector3.forward);
            Emblem(arm, middle, turn, 0.095f, Hex("63B53A"));
        }

        private static void BuildWinged()
        {
            MeshSculptor body = ArmourBody(Pearly, PearlShade, Brass);
            Skirt(body, Pearly, Brass, Royal, Brass);
            Buckle(body, 0.48f, DarkBrass, Brass);
            Jewel(body, V(0, 0.71f, 0.425f), V(0, 0.15f, 1), 0.065f, 0.09f, Brass, Sky, Ice);
            foreach (float side in Sides) body.Bend(0.018f, 0.014f, Brass, V(side * 0.07f, 0.71f, 0.42f), V(side * 0.22f, 0.79f, 0.34f), V(side * 0.33f, 0.82f, 0.2f));
            Save(body, "Winged_Body");
            Save(Cape(0.52f, 0.78f, PlaceholderArt.Cape, DarkCape, Brass), "Winged_Cape");

            var left = new MeshSculptor().Stick(Vector3.zero, LeftHand * 0.5f, 0.1f, 0.1f, Royal).Stick(LeftHand * 0.5f, LeftHand, 0.115f, 0.11f, Pearly).Ball(LeftHand, Vector3.one * 0.11f, Brass);
            Pauldron(left, -1, Pearly, Brass, 1.05f);
            KiteShield(left);
            Save(left, "Winged_LeftArm");
            var right = new MeshSculptor().Stick(Vector3.zero, Hand * 0.55f, 0.1f, 0.1f, Royal).Stick(Hand * 0.55f, Hand, 0.11f, 0.105f, Pearly).Ball(Hand, Vector3.one * 0.12f, Brass);
            Pauldron(right, 1, Pearly, Brass, 1.05f);
            Sword(right, 1.42f, 0.12f, Royal, Brass, 0.27f, Sky);
            Save(right, "Winged_SwordArm");
            Boots("Winged", Pearly, Brass, Pearly, Sky, Pearly);

            MeshSculptor helmet = Dome(Pearly);
            CheekGuards(helmet, Pearly, Brass);
            Edge(helmet, Brass, 0.64f, 0.05f);
            Ridge(helmet, Brass);
            // The brow rises to a point.
            helmet.Plate(new[] { P(-0.2f, -0.08f), P(0, 0.26f), P(0.2f, -0.08f), P(0, -0.14f) }, 0.05f, Matrix4x4.TRS(V(0, 1.79f, 0.33f), Quaternion.Euler(-24, 0, 0), Vector3.one), Brass);
            Jewel(helmet, V(0, 1.8f, 0.37f), V(0, 0.42f, 1), 0.06f, 0.09f, DarkBrass, Sky, Ice);
            foreach (float side in Sides)
            {
                for (int i = 0; i < 4; i++)
                    Feather(helmet, V(side * 0.59f, 1.44f + i * 0.02f, -0.02f - i * 0.05f), V(side * (0.7f + i * 0.045f), 2.12f - i * 0.12f, -0.12f - i * 0.16f), 0.085f, i % 2 == 0 ? Pearly : PearlShade, V(side * 0.35f, 0, 1));
                helmet.Ball(V(side * 0.6f, 1.44f, -0.04f), V(0.05f, 0.1f, 0.1f), Brass, default, 10);
            }
            Save(helmet, "Winged_Helmet");
            foreach (float side in Sides) Save(Wing(side, 1, Pearly, PearlShade, Pearly), side < 0 ? "Winged_LeftWing" : "Winged_RightWing");
        }

        private static void BuildLegend()
        {
            MeshSculptor body = ArmourBody(Golden, DarkBrass, PaleGold);
            Skirt(body, Golden, PaleGold, PlaceholderArt.Cape, PaleGold);
            Buckle(body, 0.48f, DarkBrass, PaleGold);
            Jewel(body, V(0, 0.7f, 0.43f), V(0, 0.15f, 1), 0.085f, 0.115f, PaleGold, Emerald, LightEmerald);
            Jewel(body, V(0, 0.48f, 0.455f), Vector3.forward, 0.045f, 0.05f, PaleGold, Emerald, LightEmerald);
            foreach (float side in Sides)
            {
                body.Bend(0.022f, 0.016f, PaleGold, V(side * 0.09f, 0.7f, 0.42f), V(side * 0.23f, 0.79f, 0.34f), V(side * 0.34f, 0.82f, 0.2f));
                Jewel(body, Quaternion.Euler(0, side * 42, 0) * V(0, 0.31f, 0.47f), Quaternion.Euler(0, side * 42, 0) * V(0, 0.2f, 1), 0.04f, 0.055f, PaleGold, Emerald, LightEmerald);
            }
            Save(body, "Legend_Body");
            Save(Cape(0.64f, 0.84f, PlaceholderArt.Cape, DarkCape, Golden), "Legend_Cape");

            var left = new MeshSculptor().Stick(Vector3.zero, LeftHand * 0.5f, 0.1f, 0.1f, Hex("1E6B4A")).Stick(LeftHand * 0.45f, LeftHand, 0.12f, 0.12f, Golden).Ball(LeftHand, Vector3.one * 0.125f, PaleGold);
            Pauldron(left, -1, Golden, PaleGold, 1.2f);
            Jewel(left, V(-0.17f, 0.1f, 0.14f), V(-0.8f, 0.5f, 0.8f), 0.045f, 0.06f, PaleGold, Emerald, LightEmerald);
            Jewel(left, LeftHand * 0.75f + V(-0.1f, 0, 0.08f), V(-0.8f, 0, 0.7f), 0.045f, 0.065f, PaleGold, Emerald, LightEmerald);
            Save(left, "Legend_LeftArm");
            var right = new MeshSculptor().Stick(Vector3.zero, Hand * 0.5f, 0.1f, 0.1f, Hex("1E6B4A")).Stick(Hand * 0.45f, Hand, 0.12f, 0.115f, Golden).Ball(Hand, Vector3.one * 0.13f, PaleGold);
            Pauldron(right, 1, Golden, PaleGold, 1.2f);
            Jewel(right, V(0.17f, 0.1f, 0.14f), V(0.8f, 0.5f, 0.8f), 0.045f, 0.06f, PaleGold, Emerald, LightEmerald);
            Sword(right, 1.6f, 0.145f, DarkBrass, Golden, 0.31f, Emerald);
            Save(right, "Legend_SwordArm");
            Boots("Legend", Golden, PaleGold, Golden, Emerald, null);

            MeshSculptor helmet = Dome(Golden);
            CheekGuards(helmet, Golden, PaleGold);
            Edge(helmet, PaleGold, 0.65f, 0.06f);
            // The crown grows out of the helmet, highest in front.
            for (int i = 0; i < 11; i++)
            {
                float yaw = -120 + i * 24, front = Mathf.Cos(yaw * Mathf.Deg2Rad), height = (i % 2 == 0 ? 0.2f : 0.34f) + Mathf.Max(0, front) * 0.12f + (i == 5 ? 0.12f : 0);
                Matrix4x4 place = Brow * Matrix4x4.Rotate(Quaternion.Euler(0, yaw, 0)) * Matrix4x4.TRS(V(0, 0.05f, 0.6f), Quaternion.Euler(12 + 20 * Mathf.Max(0, front), 0, 0), Vector3.one);
                helmet.Plate(new[] { P(-0.12f, 0), P(-0.085f, height * 0.45f), P(0, height), P(0.085f, height * 0.45f), P(0.12f, 0) }, 0.04f, place, i % 2 == 0 ? PaleGold : Golden);
                if (i % 2 == 1) helmet.Ball(place.MultiplyPoint3x4(V(0, height * 0.42f, 0.045f)), V(0.04f, 0.055f, 0.03f), Emerald, new Vector3(0, yaw, 0), 7);
            }
            Save(helmet, "Legend_Helmet");
            foreach (float side in Sides) Save(Wing(side, 1.15f, PaleGold, Golden, Golden), side < 0 ? "Legend_LeftWing" : "Legend_RightWing");
        }
    }
}
