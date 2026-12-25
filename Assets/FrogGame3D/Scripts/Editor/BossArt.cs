using UnityEngine;
using static FroggedUp.EditorTools.PlaceholderArt;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// The five bosses, modelled after Referance/Boss_1 to Boss_4 and the horned beetle in Referance/Enemy_Bugs.
    /// Bodies stand on y = 0 and look along z. Limbs start at their joint, so they can simply be rotated by BossRig.
    /// </summary>
    internal static class BossArt
    {
        private const float Detail = 1.15f;
        private static readonly float[] Sides = { -1, 1 };
        private static readonly Color Black = Hex("14141C"), White = Hex("FFFFFF"), Gold = Hex("F2B632"), Steel = Hex("D5E1EA");

        public static void Build()
        {
            BuildCicada();
            BuildArcher();
            BuildReaper();
            BuildHornet();
            BuildMoose();
        }

        private static Vector3 At(float x, float y, float z) => new Vector3(x, y, z);
        private static MeshSculptor New() => new MeshSculptor { DetailScale = Detail };
        private static string Name(string part, float side) => part + (side < 0 ? "Left" : "Right");

        private static MeshSculptor Ring(MeshSculptor shape, Vector3 center, Vector3 euler, float radius, float height, Color color)
        {
            var profile = new[] { new Vector2(radius * 0.8f, -height), new Vector2(radius, -height * 0.8f), new Vector2(radius * 0.92f, 0), new Vector2(radius, height * 0.8f), new Vector2(radius * 0.8f, height) };
            return shape.Lathe(profile, Matrix4x4.TRS(center, Quaternion.Euler(euler), Vector3.one), color, 12);
        }

        /// <summary>A long wing with dark veins that hangs down from its joint.</summary>
        private static MeshSculptor VeinedWing(float side, Vector2[] outline, Color pane, Color vein, Quaternion turn)
        {
            for (int i = 0; i < outline.Length; i++) outline[i].x *= side;
            var place = Matrix4x4.Rotate(turn);
            var wing = New().Plate(outline, 0.015f, place, pane);
            Vector3 root = place.MultiplyPoint3x4(outline[0]);
            for (int i = 1; i < outline.Length; i++)
            {
                Vector3 tip = place.MultiplyPoint3x4(outline[i]);
                if (i > 1 && i < outline.Length - 1) wing.Stick(root, Vector3.Lerp(root, tip, 0.94f), 0.016f, 0.01f, vein, 5);
                wing.Stick(place.MultiplyPoint3x4(outline[i - 1]), tip, 0.02f, 0.02f, vein, 5);
            }
            return wing;
        }

        /// <summary>Level 1: green armour, a high collar and long clear wings.</summary>
        private static void BuildCicada()
        {
            Color green = Hex("8DA32B"), dark = Hex("4F6420"), light = Hex("C9CE4A"), brown = Hex("8A4526"), red = Hex("B0304A"), mask = Hex("E9D3CB"), amber = Hex("E8A23A");
            var body = New()
                .Ball(At(0, 0.78f, 0), At(0.24f, 0.16f, 0.2f), dark)
                .Ball(At(0, 1.02f, 0), At(0.29f, 0.26f, 0.23f), green)
                .Ball(At(0, 1.06f, 0.1f), At(0.2f, 0.2f, 0.16f), light)
                .Ball(At(0, 1.02f, 0.13f), At(0.018f, 0.2f, 0.145f), dark, default, 8)
                .Ball(At(0, 1.22f, 0), At(0.32f, 0.09f, 0.22f), dark)
                .Ball(At(0, 1.6f, 0.02f), At(0.37f, 0.33f, 0.33f), green, default, 16)
                .Ball(At(0, 1.52f, 0.13f), At(0.28f, 0.22f, 0.25f), mask)
                .Ball(At(0, 1.83f, 0.1f), At(0.2f, 0.12f, 0.2f), amber, new Vector3(25, 0, 0))
                .Ball(At(0, 1.68f, 0.25f), At(0.32f, 0.055f, 0.15f), dark, new Vector3(-12, 0, 0))
                .Ball(At(0, 1.4f, 0.37f), At(0.06f, 0.012f, 0.02f), brown, default, 7);
            var collar = new[] { new Vector2(0.14f, 0), new Vector2(0.44f, 0.24f), new Vector2(0.4f, 0.26f), new Vector2(0.12f, 0.04f) };
            body.Lathe(collar, Matrix4x4.TRS(At(0, 1.2f, 0), Quaternion.Euler(-14, -153, 0), At(1, 1, 0.9f)), dark, 14, 235);
            foreach (float side in Sides)
            {
                body.Ball(At(side * 0.13f, 1.58f, 0.36f), At(0.085f, 0.045f, 0.03f), White, At(0, 0, side * 16), 9)
                    .Stick(At(side * 0.27f, 1.78f, 0.02f), At(side * 0.38f, 2.06f, -0.02f), 0.09f, 0.012f, dark)
                    .Bend(0.03f, 0.018f, brown, At(side * 0.13f, 1.92f, 0.1f), At(side * 0.24f, 2.2f, 0.1f), At(side * 0.42f, 2.36f, 0), At(side * 0.6f, 2.24f, -0.12f), At(side * 0.68f, 1.9f, -0.2f), At(side * 0.7f, 1.5f, -0.22f))
                    .Ball(At(side * 0.33f, 1.18f, 0), Vector3.one * 0.13f, green)
                    .Stick(At(side * 0.36f, 1.24f, 0), At(side * 0.5f, 1.38f, -0.04f), 0.06f, 0.01f, dark)
                    .Stick(At(side * 0.24f, 0.84f, 0), At(side * 0.38f, 0.98f, 0), 0.08f, 0.012f, brown);

                Vector3 wrist = At(side * 0.22f, -0.42f, 0.14f);
                var arm = New().Stick(Vector3.zero, At(side * 0.14f, -0.22f, 0.02f), 0.085f, 0.065f, green)
                    .Stick(At(side * 0.14f, -0.22f, 0.02f), wrist, 0.075f, 0.095f, light)
                    .Ball(wrist + At(side * 0.02f, -0.08f, 0.03f), At(0.09f, 0.11f, 0.08f), brown);
                Ring(arm, wrist, At(-16, 0, side * 22), 0.13f, 0.045f, Gold);
                for (int i = -1; i <= 1; i++)
                    arm.Bend(0.035f, 0.008f, brown, wrist + At(side * 0.03f + i * 0.05f, -0.14f, 0.05f), wrist + At(side * 0.05f + i * 0.08f, -0.25f, 0.1f), wrist + At(side * 0.02f + i * 0.07f, -0.32f, 0.2f));
                Save(arm, Name("Cicada_Arm", side));

                var leg = New().Ball(At(side * 0.04f, -0.18f, 0), At(0.17f, 0.25f, 0.18f), green)
                    .Ball(At(side * 0.07f, -0.16f, 0.09f), At(0.1f, 0.19f, 0.11f), light)
                    .Ball(At(side * 0.05f, -0.42f, 0.04f), At(0.1f, 0.09f, 0.1f), red)
                    .Stick(At(side * 0.05f, -0.45f, 0.02f), At(side * 0.06f, -0.68f, 0), 0.09f, 0.065f, dark)
                    .Ball(At(side * 0.07f, -0.73f, 0.07f), At(0.11f, 0.05f, 0.17f), brown);
                Ring(leg, At(side * 0.06f, -0.63f, 0), Vector3.zero, 0.11f, 0.035f, Gold);
                Save(leg, Name("Cicada_Leg", side));

                Save(VeinedWing(side, new[] { new Vector2(0, 0.1f), new Vector2(0.42f, 0.02f), new Vector2(0.86f, -0.42f), new Vector2(1.02f, -0.95f), new Vector2(0.72f, -0.92f), new Vector2(0.56f, -1.02f), new Vector2(0.36f, -0.86f), new Vector2(0.12f, -0.5f) },
                    Hex("F3F4EC"), brown, Quaternion.Euler(22, side * 18, 0)), Name("Cicada_Wing", side));
            }
            Save(body, "Cicada_Body");
        }

        /// <summary>Level 2: a six-armed spider whose own arms are the bow.</summary>
        private static void BuildArcher()
        {
            Color amber = Hex("E8962A"), brown = Hex("8C4420"), dark = Hex("3E332F"), yellow = Hex("FFE14A"), hair = Hex("EFEBDD"), red = Hex("D9421F"), teal = Hex("2E9C9C"), leather = Hex("7A5230");
            var body = New()
                .Ball(At(0, 0.86f, 0), At(0.23f, 0.17f, 0.19f), dark)
                .Ball(At(0, 1.08f, 0), At(0.25f, 0.25f, 0.2f), dark)
                .Ball(At(0, 1.08f, 0.14f), At(0.09f, 0.16f, 0.08f), yellow, default, 9)
                .Ball(At(0, 1.52f, 0.06f), At(0.26f, 0.24f, 0.24f), amber)
                .Ball(At(0, 1.66f, 0), At(0.38f, 0.26f, 0.35f), hair, default, 16)
                .Ball(At(0, 1.38f, 0.27f), At(0.055f, 0.015f, 0.02f), brown, default, 7)
                // The tail of hair on top.
                .Bend(0.1f, 0.02f, hair, At(0, 1.88f, -0.08f), At(0.03f, 2.08f, -0.18f), At(-0.04f, 2.2f, -0.36f), At(-0.12f, 2.42f, -0.42f))
                // The large abdomen, with a pointed end.
                .Ball(At(0, 0.86f, -0.66f), At(0.5f, 0.47f, 0.56f), dark, new Vector3(-12, 0, 0), 18)
                .Stick(At(0, 0.66f, -1.08f), At(0, 0.46f, -1.32f), 0.2f, 0.02f, dark);
            Ring(body, At(0, 0.94f, 0), At(0, 0, 10), 0.26f, 0.045f, leather);
            body.Ball(At(-0.25f, 0.88f, 0.08f), At(0.1f, 0.1f, 0.08f), leather);
            // Spots that follow the abdomen's surface.
            var spots = new[] { At(0, 1, 0.1f), At(0.6f, 0.8f, -0.1f), At(-0.6f, 0.8f, 0), At(0.2f, 0.85f, -0.7f), At(-0.45f, 0.6f, -0.75f), At(0.95f, 0.2f, 0), At(-0.95f, 0.2f, -0.1f), At(0.75f, 0.2f, -0.7f), At(-0.1f, 0.3f, -1) };
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 direction = spots[i].normalized;
                Vector3 place = At(0, 0.86f, -0.66f) + Quaternion.Euler(-12, 0, 0) * Vector3.Scale(direction, At(0.48f, 0.45f, 0.54f));
                body.Ball(place, new Vector3(0.14f, 0.035f, 0.17f) * (1 - i % 3 * 0.2f), yellow, Quaternion.FromToRotation(Vector3.up, direction).eulerAngles, 9);
            }
            // The quiver on its back.
            Vector3 low = At(0.14f, 1, -0.26f), high = At(-0.24f, 1.44f, -0.3f), up = (high - low).normalized;
            body.Stick(low, high, 0.08f, 0.1f, leather);
            for (int i = 0; i < 4; i++)
            {
                Vector3 shaft = high + At((i % 2 - 0.5f) * 0.1f, 0, (i / 2 - 0.5f) * 0.1f);
                body.Stick(shaft, shaft + up * 0.2f, 0.02f, 0.02f, hair, 5).Stick(shaft + up * 0.12f, shaft + up * 0.28f, 0.05f, 0.035f, teal, 5);
            }
            foreach (float side in Sides)
            {
                body.Ball(At(side * 0.15f, 1.55f, 0.27f), At(0.115f, 0.145f, 0.07f), red, At(0, side * 18, side * 12), 11)
                    .Ball(At(side * 0.13f, 1.6f, 0.335f), At(0.035f, 0.045f, 0.02f), Hex("FFC9A0"), default, 6)
                    .Ball(At(side * 0.08f, 1.77f, 0.29f), Vector3.one * 0.05f, red, default, 7)
                    .Ball(At(side * 0.25f, 1.76f, 0.22f), Vector3.one * 0.05f, red, default, 7)
                    .Ball(At(side * 0.35f, 1.62f, 0.13f), Vector3.one * 0.05f, red, default, 7)
                    .Ball(At(side * 0.24f, 1.22f, 0), Vector3.one * 0.12f, amber);

                // Two bent arms behind, like the legs of a spider.
                var arms = New();
                for (int i = 0; i < 2; i++)
                {
                    float drop = i * 0.24f;
                    Vector3 elbow = At(side * 0.46f, 0.2f - drop, -0.12f), wrist = At(side * 0.74f, 0.32f - drop * 1.9f, 0.1f), hand = At(side * 0.7f, 0.08f - drop * 1.9f, 0.32f);
                    arms.Stick(At(0, -drop * 0.6f, 0), elbow, 0.075f, 0.055f, amber).Stick(elbow, wrist, 0.075f, 0.05f, brown).Stick(wrist, hand, 0.05f, 0.04f, dark)
                        .Bend(0.035f, 0.008f, brown, hand, hand + At(side * 0.08f, -0.08f, 0.05f), hand + At(side * 0.03f, -0.13f, 0.13f))
                        .Bend(0.035f, 0.008f, brown, hand, hand + At(-side * 0.07f, -0.06f, 0.07f), hand + At(-side * 0.02f, -0.12f, 0.14f));
                }
                Save(arms, Name("Archer_Arm", side));

                Save(New().Stick(Vector3.zero, At(side * 0.05f, -0.38f, 0.04f), 0.135f, 0.085f, amber)
                    .Ball(At(side * 0.05f, -0.4f, 0.04f), Vector3.one * 0.1f, brown)
                    .Stick(At(side * 0.05f, -0.42f, 0.04f), At(side * 0.1f, -0.76f, 0), 0.075f, 0.055f, dark)
                    .Bend(0.05f, 0.012f, brown, At(side * 0.1f, -0.78f, 0), At(side * 0.15f, -0.8f, 0.12f), At(side * 0.13f, -0.8f, 0.24f))
                    .Bend(0.05f, 0.012f, brown, At(side * 0.1f, -0.78f, 0), At(side * 0.04f, -0.8f, 0.12f), At(side * 0.07f, -0.8f, 0.24f)), Name("Archer_Leg", side));
            }
            Save(body, "Archer_Body");

            // Both front arms hold the string, so bow and arrow are one part that starts between the shoulders.
            Vector3 left = At(-0.86f, 0.3f, 0.5f), right = At(0.86f, -0.06f, 0.5f), draw = At(0, 0.06f, 0.24f);
            var bow = New();
            foreach (Vector3 end in new[] { left, right })
            {
                float side = Mathf.Sign(end.x);
                Vector3 elbow = At(side * 0.6f, end.y * 0.6f, 0.68f);
                bow.Stick(At(side * 0.2f, 0, 0.02f), elbow, 0.08f, 0.06f, amber).Stick(elbow, end, 0.08f, 0.05f, brown)
                    .Bend(0.04f, 0.01f, dark, end, end + At(side * 0.1f, 0.05f, -0.06f), end + At(side * 0.1f, 0.12f, -0.14f))
                    .Bend(0.04f, 0.01f, dark, end, end + At(side * 0.12f, -0.03f, 0.02f), end + At(side * 0.18f, -0.06f, -0.08f))
                    .Stick(end, draw, 0.013f, 0.013f, White, 4);
            }
            Save(ArrowShape(bow, draw, 1.15f), "Archer_Bow");
            Save(ArrowShape(New(), At(0, 0, -0.7f), 1.4f), "Shot_Arrow");
        }

        private static MeshSculptor ArrowShape(MeshSculptor shape, Vector3 tail, float length)
        {
            Vector3 tip = tail + Vector3.forward * length;
            return shape.Stick(tail, tip, 0.028f, 0.028f, Hex("EFEBDD"), 6).Stick(tip, tip + Vector3.forward * 0.26f, 0.085f, 0.008f, Steel, 6)
                .Ball(tail + Vector3.forward * 0.12f, At(0.1f, 0.015f, 0.16f), Hex("2E9C9C"), default, 7)
                .Ball(tail + Vector3.forward * 0.12f, At(0.015f, 0.1f, 0.16f), Hex("2E9C9C"), default, 7);
        }

        /// <summary>Level 3: a hunched, plated crawler with two scythes on its back.</summary>
        private static void BuildReaper()
        {
            Color plate = Hex("7B7A8C"), light = Hex("A3A5B5"), dark = Hex("45424F"), bone = Hex("F6EDC0"), eye = Hex("B9FF4A"), tongue = Hex("E08A2E");
            var body = New()
                .Ball(At(0, 0.72f, -0.1f), At(0.44f, 0.34f, 0.6f), dark, new Vector3(-10, 0, 0), 16)
                // Overlapping plates, from the tail to the neck.
                .Ball(At(0, 0.68f, -0.66f), At(0.3f, 0.27f, 0.22f), plate, new Vector3(20, 0, 0))
                .Ball(At(0, 0.84f, -0.42f), At(0.41f, 0.3f, 0.24f), light, new Vector3(12, 0, 0))
                .Ball(At(0, 0.96f, -0.1f), At(0.48f, 0.32f, 0.27f), plate)
                .Ball(At(0, 0.98f, 0.2f), At(0.44f, 0.31f, 0.25f), light, new Vector3(-12, 0, 0))
                // The head hangs low in front.
                .Ball(At(0, 0.86f, 0.56f), At(0.35f, 0.32f, 0.32f), plate, new Vector3(18, 0, 0), 16)
                .Ball(At(0, 1.02f, 0.56f), At(0.3f, 0.18f, 0.27f), light, new Vector3(18, 0, 0))
                .Ball(At(0, 0.66f, 0.76f), At(0.18f, 0.13f, 0.14f), dark)
                .Bend(0.075f, 0.04f, tongue, At(0, 0.64f, 0.84f), At(0.02f, 0.6f, 0.98f), At(0.03f, 0.48f, 1.04f))
                .Stick(At(0.03f, 0.45f, 1.04f), At(0.03f, 0.26f, 1.05f), 0.015f, 0.01f, Hex("FFC46B"), 5)
                .Ball(At(0.03f, 0.22f, 1.05f), At(0.035f, 0.05f, 0.035f), Hex("FFC46B"), default, 7);
            var tooth = new[] { new Vector2(0, 0.02f), new Vector2(0.16f, -0.12f), new Vector2(0.17f, -0.32f), new Vector2(0.04f, -0.52f), new Vector2(0.07f, -0.36f), new Vector2(0.02f, -0.3f), new Vector2(0.04f, -0.22f), new Vector2(-0.04f, -0.12f) };
            // Narrow at the shoulder, wide in the middle, with a hooked tip.
            var scythe = new[] { new Vector2(-0.05f, 0), new Vector2(0.07f, 0), new Vector2(0.17f, 0.34f), new Vector2(0.13f, 0.46f), new Vector2(0.2f, 0.62f), new Vector2(0.13f, 1), new Vector2(-0.16f, 1.5f), new Vector2(-0.12f, 1.12f), new Vector2(-0.18f, 0.72f) };
            foreach (float side in Sides)
            {
                Matrix4x4 mirror = Matrix4x4.Scale(At(side, 1, 1));
                body.Ball(At(side * 0.17f, 0.86f, 0.83f), At(0.1f, 0.07f, 0.045f), Black, At(8, side * 22, side * 20), 10)
                    .Ball(At(side * 0.17f, 0.865f, 0.855f), At(0.075f, 0.05f, 0.04f), eye, At(8, side * 22, side * 20), 10)
                    .Plate(tooth, 0.05f, Matrix4x4.TRS(At(side * 0.2f, 0.68f, 0.8f), Quaternion.Euler(-24, side * 14, 0), Vector3.one) * mirror, light);

                Save(New().Ball(Vector3.zero, Vector3.one * 0.13f, dark)
                    .Stick(Vector3.zero, At(side * 0.09f, 0.2f, -0.05f), 0.09f, 0.07f, dark)
                    .Plate(scythe, 0.05f, Matrix4x4.TRS(At(side * 0.09f, 0.16f, -0.05f), Quaternion.Euler(-12, side * 28, side * -16), Vector3.one * 1.05f) * mirror, bone), Name("Reaper_Scythe", side));

                foreach (bool front in new[] { true, false })
                {
                    float reach = front ? 0.16f : -0.2f;
                    Vector3 knee = At(side * 0.42f, 0.1f, reach);
                    var claw = new[] { new Vector2(-0.11f, 0.08f), new Vector2(0.11f, 0.08f), new Vector2(0.16f, -0.22f), new Vector2(0.09f, -0.52f), new Vector2(-0.05f, -0.8f), new Vector2(-0.04f, -0.56f), new Vector2(-0.09f, -0.5f), new Vector2(-0.07f, -0.38f), new Vector2(-0.14f, -0.3f), new Vector2(-0.1f, -0.18f) };
                    Save(New().Stick(Vector3.zero, knee, 0.13f, 0.12f, dark)
                        .Ball(knee * 0.72f + Vector3.up * 0.04f, At(0.2f, 0.15f, 0.17f), light, At(0, 0, side * 14))
                        .Ball(knee, Vector3.one * 0.13f, dark)
                        .Plate(claw, 0.1f, Matrix4x4.TRS(knee, Quaternion.Euler(0, side * (front ? -35 : 35), 0), Vector3.one) * mirror, plate), Name(front ? "Reaper_FrontLeg" : "Reaper_BackLeg", side));
                }
            }
            Save(body, "Reaper_Body");

            Color acid = Hex("A8E83A");
            Save(New().Ball(Vector3.zero, Vector3.one * 0.32f, acid).Stick(Vector3.zero, At(0, 0, -0.75f), 0.27f, 0.03f, acid)
                .Ball(At(0.12f, 0.12f, 0.2f), Vector3.one * 0.09f, Hex("E8FFB0"), default, 7), "Shot_Acid");
        }

        /// <summary>Level 4: white and gold armour, a fur collar and a great striped sting.</summary>
        private static void BuildHornet()
        {
            Color yellow = Hex("FFC21F"), dark = Hex("2E2A33"), armour = Hex("EEF0F6"), grey = Hex("A9ADBD"), fur = Hex("3B2A28"), gem = Hex("E3182D"), wing = Hex("DCC3F2"), vein = Hex("7D5AA6"), mask = Hex("F2D2C0");
            var body = New()
                .Ball(At(0, 0.8f, 0), At(0.25f, 0.18f, 0.2f), armour)
                .Ball(At(0, 1.02f, 0), At(0.26f, 0.23f, 0.2f), armour)
                .Ball(At(0, 1.13f, 0.03f), At(0.29f, 0.16f, 0.21f), yellow)
                .Ball(At(0, 1.13f, 0.12f), At(0.05f, 0.15f, 0.13f), dark, default, 9)
                .Ball(At(0, 1.6f, 0), At(0.37f, 0.33f, 0.34f), armour, default, 16)
                .Ball(At(0, 1.5f, 0.12f), At(0.26f, 0.2f, 0.24f), mask)
                .Ball(At(0, 1.68f, 0.24f), At(0.3f, 0.07f, 0.15f), grey, new Vector3(-10, 0, 0))
                .Ball(At(0, 1.78f, 0), At(0.03f, 0.17f, 0.33f), grey, default, 10)
                .Ball(At(0.02f, 1.39f, 0.35f), At(0.05f, 0.012f, 0.015f), gem, default, 7)
                // The abdomen, tilted down behind.
                .Ball(At(0, 0.8f, -0.66f), At(0.42f, 0.42f, 0.62f), yellow, new Vector3(-24, 0, 0), 18)
                .Bend(0.09f, 0.008f, dark, At(0, 0.52f, -1.18f), At(0, 0.36f, -1.36f), At(0, 0.12f, -1.42f));
            for (int i = 0; i < 4; i++)
            {
                float along = -0.66f + i * 0.4f, size = Mathf.Sqrt(1 - along * along) + 0.035f;
                Vector3 center = At(0, 0.8f, -0.66f) + Quaternion.Euler(-24, 0, 0) * At(0, 0, along * 0.62f);
                body.Ball(center, At(0.42f * size, 0.42f * size, 0.075f), dark, new Vector3(-24, 0, 0), 16);
            }
            for (int i = 0; i < 14; i++)
            {
                Vector3 outwards = Quaternion.Euler(0, i * 360f / 14, 0) * Vector3.forward;
                body.Stick(At(0, 1.27f, 0.02f) + outwards * 0.12f, At(0, 1.27f + (i % 2) * 0.08f, 0.02f) + outwards * 0.38f, 0.1f, 0.015f, fur, 6);
            }
            foreach (float side in Sides)
            {
                body.Ball(At(side * 0.12f, 1.54f, 0.34f), At(0.065f, 0.04f, 0.03f), dark, At(0, 0, side * 14), 9)
                    .Ball(At(side * 0.12f, 1.545f, 0.362f), At(0.03f, 0.026f, 0.02f), Hex("FFB02E"), default, 7)
                    .Ball(At(side * 0.25f, 1.79f, 0.17f), At(0.13f, 0.13f, 0.11f), dark)
                    .Ball(At(side * 0.23f, 1.83f, 0.26f), At(0.045f, 0.045f, 0.03f), grey, default, 7)
                    .Bend(0.035f, 0.03f, dark, At(side * 0.1f, 1.88f, 0.16f), At(side * 0.18f, 2.16f, 0.24f), At(side * 0.3f, 2.06f, 0.46f))
                    .Ball(At(side * 0.31f, 2.04f, 0.48f), Vector3.one * 0.045f, yellow, default, 7);

                var arm = New().Ball(At(side * 0.05f, 0, 0), At(0.16f, 0.17f, 0.16f), armour)
                    .Ball(At(side * 0.13f, 0.05f, 0.07f), At(0.085f, 0.095f, 0.085f), gem, default, 9)
                    .Stick(At(side * 0.05f, -0.05f, 0), At(side * 0.2f, -0.24f, 0), 0.08f, 0.07f, dark)
                    .Stick(At(side * 0.2f, -0.24f, 0), At(side * 0.2f, -0.44f, 0.2f), 0.09f, 0.075f, yellow)
                    .Ball(At(side * 0.2f, -0.48f, 0.25f), Vector3.one * 0.095f, dark);
                for (int i = 0; i < 9; i++)
                {
                    Vector3 outwards = Quaternion.Euler(0, i * 40, 0) * Vector3.forward;
                    arm.Stick(At(side * 0.19f, -0.23f, 0) + outwards * 0.05f, At(side * 0.19f, -0.23f + (i % 2) * 0.05f, 0) + outwards * 0.2f, 0.07f, 0.01f, fur, 5);
                }
                for (int i = -1; i <= 1; i++) arm.Stick(At(side * 0.2f + i * 0.05f, -0.5f, 0.3f), At(side * 0.2f + i * 0.08f, -0.56f, 0.44f), 0.035f, 0.01f, dark, 6);
                Save(arm, Name("Hornet_Arm", side));

                Save(New().Ball(At(side * 0.03f, -0.12f, 0), At(0.15f, 0.2f, 0.16f), armour)
                    .Ball(At(side * 0.15f, -0.07f, 0.04f), At(0.055f, 0.1f, 0.09f), gem, default, 9)
                    .Stick(At(side * 0.04f, -0.26f, 0), At(side * 0.05f, -0.4f, 0.02f), 0.11f, 0.095f, yellow)
                    .Ball(At(side * 0.05f, -0.45f, 0.05f), At(0.1f, 0.1f, 0.1f), dark)
                    .Stick(At(side * 0.05f, -0.48f, 0.02f), At(side * 0.06f, -0.7f, 0), 0.09f, 0.07f, yellow)
                    .Ball(At(side * 0.06f, -0.74f, 0.06f), At(0.1f, 0.055f, 0.17f), armour), Name("Hornet_Leg", side));

                var wings = VeinedWing(side, new[] { new Vector2(0, 0), new Vector2(0.4f, 0.3f), new Vector2(1.02f, 0.62f), new Vector2(1.16f, 0.5f), new Vector2(0.9f, 0.1f), new Vector2(0.42f, -0.1f) }, wing, vein, Quaternion.Euler(28, side * 14, 0));
                var small = new[] { new Vector2(0, -0.02f), new Vector2(side * 0.42f, -0.02f), new Vector2(side * 0.78f, -0.02f), new Vector2(side * 0.72f, -0.24f), new Vector2(side * 0.36f, -0.26f) };
                Save(wings.Plate(small, 0.015f, Matrix4x4.TRS(At(0, -0.04f, -0.05f), Quaternion.Euler(28, side * 14, 0), Vector3.one), Hex("C9A8E8")), Name("Hornet_Wing", side));
            }
            Save(body, "Hornet_Body");

            Save(New().Stick(At(0, 0, -0.4f), At(0, 0, 0.75f), 0.16f, 0.008f, dark).Ball(At(0, 0, -0.42f), At(0.2f, 0.2f, 0.24f), yellow)
                .Ball(At(0, 0, -0.36f), At(0.205f, 0.205f, 0.05f), dark), "Shot_Sting");
        }

        /// <summary>Level 5: a giant with antlers like shovels and four strong arms.</summary>
        private static void BuildMoose()
        {
            Color hide = Hex("8A7B70"), dark = Hex("5E5049"), shell = Hex("8E2F26"), belly = Hex("FFC278"), line = Hex("B97F45"), hand = Hex("FFCF99"), nose = Hex("B8452F");
            var body = New()
                .Ball(At(0, 0.98f, -0.14f), At(0.76f, 0.62f, 0.52f), shell, default, 18)
                .Ball(At(0, 0.98f, -0.2f), At(0.03f, 0.63f, 0.53f), Hex("5A1A18"), default, 12)
                .Ball(At(0, 0.96f, 0.04f), At(0.7f, 0.58f, 0.48f), hide, default, 18)
                .Ball(At(0, 0.94f, 0.13f), At(0.61f, 0.51f, 0.46f), belly, default, 18)
                .Ball(At(0, 1.5f, 0.24f), At(0.34f, 0.28f, 0.3f), hide, default, 15)
                .Ball(At(0, 1.42f, 0.5f), At(0.27f, 0.13f, 0.15f), nose)
                .Ball(At(0, 1.33f, 0.5f), At(0.18f, 0.05f, 0.12f), Hex("6E241B"), default, 9)
                .Ball(At(0.09f, 1.5f, 0.6f), At(0.04f, 0.02f, 0.03f), Hex("FF9A80"), default, 6);
            for (int i = 0; i < 3; i++)
            {
                float height = (i - 1) * 0.42f, size = Mathf.Sqrt(1 - height * height) + 0.006f;
                body.Ball(At(0, 0.94f + height * 0.51f, 0.13f), At(0.61f * size, 0.014f, 0.46f * size), line, default, 16);
            }
            // A broad shovel with a deep notch, as in the picture.
            var shovel = new[] { new Vector2(0.02f, -0.1f), new Vector2(0.16f, 0.02f), new Vector2(0.14f, 0.52f), new Vector2(0.62f, 0.56f), new Vector2(0.96f, 0.6f), new Vector2(1.02f, 0.3f), new Vector2(0.94f, -0.02f), new Vector2(0.6f, -0.1f) };
            foreach (float side in Sides)
            {
                body.Ball(At(side * 0.18f, 1.62f, 0.44f), At(0.115f, 0.12f, 0.09f), White, default, 11)
                    .Ball(At(side * 0.16f, 1.65f, 0.52f), At(0.05f, 0.06f, 0.035f), Black, default, 8)
                    .Ball(At(side * 0.19f, 1.77f, 0.45f), At(0.15f, 0.055f, 0.09f), shell, At(0, 0, side * 24));

                Matrix4x4 place = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-24, side * -10, 0), At(side, 1, 1));
                var antler = New().Plate(shovel, 0.08f, place, hide);
                antler.Stick(place.MultiplyPoint3x4(At(-0.12f, -0.12f, 0)), place.MultiplyPoint3x4(At(0.16f, 0, 0)), 0.1f, 0.12f, dark)
                    .Bend(0.12f, 0.07f, hide, place.MultiplyPoint3x4(At(0.88f, 0.5f, 0)), place.MultiplyPoint3x4(At(1.04f, 0.74f, 0)), place.MultiplyPoint3x4(At(1.18f, 0.96f, 0)))
                    .Stick(place.MultiplyPoint3x4(At(1.02f, 0.72f, 0)), place.MultiplyPoint3x4(At(0.8f, 0.92f, 0)), 0.09f, 0.055f, hide);
                Save(antler, Name("Moose_Antler", side));

                // An upper and a lower arm on each side.
                foreach (bool upper in new[] { true, false })
                {
                    float size = upper ? 1 : 0.82f;
                    Vector3 elbow = At(side * 0.3f, -0.18f, 0.06f) * size, wrist = At(side * 0.38f, -0.44f, 0.24f) * size;
                    var arm = New().Ball(Vector3.zero, Vector3.one * 0.19f * size, hide).Stick(Vector3.zero, elbow, 0.17f * size, 0.16f * size, hide)
                        .Stick(elbow, wrist, 0.18f * size, 0.15f * size, dark)
                        .Ball(wrist + At(side * 0.02f, -0.08f, 0.05f) * size, Vector3.one * 0.14f * size, hand);
                    for (int i = -1; i <= 1; i++) arm.Ball(wrist + At(side * 0.02f + i * 0.09f, -0.16f, 0.13f) * size, Vector3.one * 0.06f * size, hand, default, 7);
                    Save(arm, Name(upper ? "Moose_UpperArm" : "Moose_LowerArm", side));
                }
                Save(New().Stick(Vector3.zero, At(side * 0.04f, -0.34f, 0.02f), 0.2f, 0.17f, dark)
                    .Ball(At(side * 0.05f, -0.42f, 0.1f), At(0.18f, 0.08f, 0.24f), hand), Name("Moose_Leg", side));
            }
            Save(body, "Moose_Body");

            Save(New().Ball(Vector3.zero, At(0.42f, 0.36f, 0.4f), Hex("8E98A6"), At(10, 30, 0), 8).Ball(At(0.2f, 0.16f, 0.1f), At(0.24f, 0.2f, 0.22f), Hex("ABB5C0"), default, 7)
                .Ball(At(-0.2f, 0.05f, -0.16f), At(0.24f, 0.22f, 0.24f), Hex("7A8492"), default, 7), "Shot_Rock");
        }
    }
}
