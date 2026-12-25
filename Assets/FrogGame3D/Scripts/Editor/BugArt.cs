using UnityEngine;
using static FroggedUp.EditorTools.PlaceholderArt;

namespace FroggedUp.EditorTools
{
    /// <summary>The normal bugs, modelled after Referance/Enemy_Bugs. They stand on y = 0 and look along z.</summary>
    internal static class BugArt
    {
        private const float Detail = 0.72f;
        private static readonly float[] Sides = { -1, 1 };
        private static readonly Color Black = Hex("14141C"), White = Hex("FFFFFF");

        public static void Build()
        {
            Save(ShieldBug(), "NormalBug");
            Save(Fly(), "SpeedBug");
            Save(StagBeetle(), "ArmoredBug");
            Save(Firefly(), "GoldenBug");
        }

        private static Vector3 At(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A ball eye with a pupil that looks forward and a little up, towards the camera.</summary>
        private static void Eyes(MeshSculptor bug, float x, float y, float z, float size, Color ball, float pupil = 0.5f)
        {
            foreach (float side in Sides)
                bug.Ball(At(side * x, y, z), new Vector3(size, size, size * 0.8f), ball, default, 10)
                    .Ball(At(side * (x - size * 0.1f), y + size * 0.25f, z + size * 0.62f), new Vector3(size, size, size * 0.6f) * pupil, Black, default, 7);
        }

        /// <summary>Orange shell, brown striped belly and four waving arms.</summary>
        private static MeshSculptor ShieldBug()
        {
            Color shell = Hex("F0602B"), rim = Hex("B93A1C"), belly = Hex("C08470"), line = Hex("6B4038"), limb = Hex("C98F78"), head = Hex("8E7468");
            var shape = new[] { new Vector2(-0.4f, 0.95f), new Vector2(0, 0.9f), new Vector2(0.4f, 0.95f), new Vector2(0.52f, 0.7f), new Vector2(0.42f, 0.35f), new Vector2(0, 0.08f), new Vector2(-0.42f, 0.35f), new Vector2(-0.52f, 0.7f) };
            var bug = new MeshSculptor { DetailScale = Detail }
                .Plate(shape, 0.16f, Matrix4x4.Translate(At(0, 0.05f, -0.1f)), rim)
                .Ball(At(0, 0.62f, -0.16f), At(0.42f, 0.42f, 0.2f), shell)
                .Ball(At(0, 0.64f, -0.18f), At(0.025f, 0.42f, 0.2f), rim, default, 8)
                .Ball(At(0, 0.6f, 0.04f), At(0.33f, 0.38f, 0.17f), belly)
                .Ball(At(0, 1.08f, 0.04f), At(0.25f, 0.2f, 0.22f), head);
            for (int i = 0; i < 3; i++) bug.Ball(At(0, 0.42f + i * 0.17f, 0.06f), At(0.31f - Mathf.Abs(i - 1) * 0.03f, 0.018f, 0.165f), line, default, 9);
            Eyes(bug, 0.13f, 1.14f, 0.17f, 0.125f, White);
            foreach (float side in Sides)
            {
                bug.Bend(0.025f, 0.018f, line, At(side * 0.1f, 1.22f, 0.02f), At(side * 0.2f, 1.46f, 0), At(side * 0.36f, 1.4f, 0.08f), At(side * 0.4f, 1.22f, 0.12f))
                    .Stick(At(side * 0.15f, 0.26f, 0.02f), At(side * 0.19f, 0.03f, 0.04f), 0.04f, 0.035f, limb, 6)
                    .Ball(At(side * 0.2f, 0.03f, 0.1f), At(0.07f, 0.035f, 0.11f), limb, default, 7);
                for (int i = 0; i < 2; i++)
                    bug.Bend(0.035f, 0.025f, limb, At(side * 0.3f, 0.78f - i * 0.24f, 0.1f), At(side * 0.5f, 0.7f - i * 0.22f, 0.2f), At(side * 0.6f, 0.84f - i * 0.24f, 0.28f));
            }
            return bug;
        }

        /// <summary>Small and dark, leaning into its flight.</summary>
        private static MeshSculptor Fly()
        {
            Color body = Hex("4A5273"), dark = Hex("2C3048"), eye = Hex("DDE6F5"), wing = Hex("E3F1FA");
            var bug = new MeshSculptor { DetailScale = Detail }
                .Ball(At(0, 0.36f, -0.24f), At(0.21f, 0.2f, 0.38f), dark, new Vector3(-28, 0, 0))
                .Ball(At(0, 0.58f, 0.02f), At(0.28f, 0.24f, 0.25f), body)
                .Ball(At(0, 0.74f, -0.02f), At(0.22f, 0.1f, 0.18f), Hex("6C77A3"), default, 10)
                .Ball(At(0, 0.78f, 0.3f), At(0.26f, 0.22f, 0.22f), dark)
                .Ball(At(0, 0.7f, 0.5f), At(0.07f, 0.05f, 0.06f), body, default, 7);
            for (int i = 0; i < 2; i++) bug.Ball(At(0, 0.36f - i * 0.08f, -0.26f - i * 0.15f), At(0.215f - i * 0.03f, 0.205f - i * 0.03f, 0.03f), body, new Vector3(-28, 0, 0), 9);
            Eyes(bug, 0.17f, 0.86f, 0.38f, 0.15f, eye, 0.42f);
            foreach (float side in Sides)
            {
                bug.Wing(At(side * 0.46f, 0.72f, -0.16f), At(0.4f, 0.02f, 0.17f), side * 24, wing)
                    .Bend(0.018f, 0.014f, Black, At(side * 0.08f, 0.96f, 0.34f), At(side * 0.12f, 1.16f, 0.4f), At(side * 0.2f, 1.24f, 0.5f));
                for (int i = 0; i < 3; i++)
                    bug.Bend(0.026f, 0.018f, Black, At(side * 0.2f, 0.48f, 0.14f - i * 0.12f), At(side * 0.36f, 0.4f, 0.18f - i * 0.17f), At(side * 0.33f, 0.14f, 0.16f - i * 0.2f));
            }
            return bug;
        }

        /// <summary>Broad and heavy, with toothed jaws, long feelers and a shoulder bag.</summary>
        private static MeshSculptor StagBeetle()
        {
            Color shell = Hex("8B7A74"), line = Hex("4A3F42"), jaw = Hex("C7A28E"), head = Hex("6A5B5A"), strap = Hex("D9A43B"), bag = Hex("9A6A2C");
            var bug = new MeshSculptor { DetailScale = Detail }
                .Ball(At(0, 0.58f, -0.06f), At(0.56f, 0.5f, 0.46f), shell, default, 15)
                .Ball(At(0, 0.98f, 0.02f), At(0.42f, 0.16f, 0.34f), line)
                .Ball(At(0, 1.12f, 0.16f), At(0.29f, 0.2f, 0.24f), head);
            // Ridges along the shell.
            for (int i = -2; i <= 2; i++)
                bug.Ball(At(0, 0.58f, -0.06f), At(0.02f, 0.505f, 0.468f), line, new Vector3(0, i * 32, 0), 11);
            var ring = new[] { new Vector2(0.99f, -0.05f), new Vector2(1.05f, -0.045f), new Vector2(1.05f, 0.045f), new Vector2(0.99f, 0.05f) };
            bug.Lathe(ring, Matrix4x4.TRS(At(0, 0.62f, -0.06f), Quaternion.Euler(0, 0, 38), At(0.56f, 1, 0.47f)), strap, 14)
                .Ball(At(-0.52f, 0.3f, 0.14f), At(0.17f, 0.17f, 0.1f), bag, new Vector3(0, -40, 0), 9);
            Eyes(bug, 0.19f, 1.2f, 0.28f, 0.115f, Hex("FFE27A"));
            foreach (float side in Sides)
            {
                bug.Bend(0.1f, 0.03f, jaw, At(side * 0.1f, 1.1f, 0.34f), At(side * 0.33f, 1.16f, 0.58f), At(side * 0.32f, 1.24f, 0.86f), At(side * 0.08f, 1.32f, 1.06f))
                    .Stick(At(side * 0.32f, 1.2f, 0.74f), At(side * 0.13f, 1.22f, 0.76f), 0.055f, 0.012f, jaw, 6)
                    .Bend(0.032f, 0.02f, Black, At(side * 0.24f, 1.08f, 0.28f), At(side * 0.56f, 1.14f, 0.4f), At(side * 0.8f, 0.86f, 0.42f), At(side * 0.72f, 0.56f, 0.44f));
                for (int i = 0; i < 3; i++)
                    bug.Bend(0.055f, 0.035f, line, At(side * 0.36f, 0.32f, 0.22f - i * 0.24f), At(side * 0.54f, 0.24f, 0.26f - i * 0.28f), At(side * 0.55f, 0.02f, 0.28f - i * 0.3f));
            }
            return bug;
        }

        /// <summary>The rich one: a glowing belly and a spear.</summary>
        private static MeshSculptor Firefly()
        {
            Color dark = Hex("4B4B57"), light = Hex("7C7C8C"), glow = Hex("FFC91F"), shine = Hex("FFF0A0"), eye = Hex("FFB71C");
            var bug = new MeshSculptor { DetailScale = Detail }
                .Ball(At(0, 0.48f, 0), At(0.3f, 0.38f, 0.28f), glow, default, 14)
                .Ball(At(-0.1f, 0.56f, 0.2f), At(0.07f, 0.16f, 0.09f), shine, default, 8)
                .Ball(At(0, 0.85f, -0.02f), At(0.27f, 0.15f, 0.24f), light)
                .Ball(At(0, 0.94f, -0.02f), At(0.25f, 0.1f, 0.23f), dark)
                .Ball(At(0, 1.2f, 0.02f), At(0.27f, 0.28f, 0.25f), dark, default, 14)
                .Stick(At(0.52f, 0.02f, 0.16f), At(0.52f, 1.65f, 0.16f), 0.03f, 0.03f, Hex("7A4A35"), 6)
                .Stick(At(0.52f, 1.6f, 0.16f), At(0.52f, 1.66f, 0.16f), 0.06f, 0.06f, dark, 6)
                .Stick(At(0.52f, 1.68f, 0.16f), At(0.52f, 1.98f, 0.16f), 0.1f, 0.01f, Hex("E4ECF2"), 5);
            Eyes(bug, 0.16f, 1.24f, 0.17f, 0.13f, eye, 0.55f);
            foreach (float side in Sides)
                bug.Bend(0.035f, 0.03f, dark, At(side * 0.07f, 1.42f, 0), At(side * 0.09f, 1.58f, 0.02f), At(side * 0.2f, 1.7f, 0.06f))
                    .Bend(0.045f, 0.04f, dark, At(side * 0.24f, 0.86f, 0.04f), At(side * 0.42f, 0.7f, 0.08f), At(side * 0.5f, 0.82f, 0.16f))
                    .Stick(At(side * 0.13f, 0.18f, 0), At(side * 0.14f, 0.03f, 0.02f), 0.05f, 0.05f, dark, 6)
                    .Ball(At(side * 0.14f, 0.03f, 0.08f), At(0.075f, 0.035f, 0.11f), dark, default, 7);
            return bug;
        }
    }
}
