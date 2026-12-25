using System.Collections.Generic;
using UnityEngine;
using static FroggedUp.EditorTools.PlaceholderArt;
using Random = System.Random;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// The garden around the lawn, modelled after Referance/Artstyle and UI: leafy square hedges, mossy stones, archery targets and barrels.
    /// Everything is baked into a few large meshes in world space, so the whole garden costs only a few draw calls.
    /// </summary>
    internal static class GardenArt
    {
        internal const int Sectors = 12;
        private const float Tile = 2, LawnRadius = 33;

        /// <summary>Ponds on the lawn as x, z and radius. The ground material and the lily pads use the same list.</summary>
        internal static readonly Vector3[] Ponds =
        {
            new Vector3(9, 8, 2.7f), new Vector3(-10, 5, 3), new Vector3(6, -12, 2.9f), new Vector3(-9, -14, 2.5f),
            new Vector3(20, -4, 3.1f), new Vector3(-21, -5, 2.7f), new Vector3(0, 21, 3.2f), new Vector3(-16, 19, 2.5f)
        };

        private static readonly Color[] Leaves = { Hex("2F5B3A"), Hex("3B6E3F"), Hex("4C8344"), Hex("5F974A") };
        private static readonly Color HedgeCore = Hex("234A38"), SunLeaf = Hex("94B94E"), Night = Hex("173239"), StoneDark = Hex("74827A"), StoneLight = Hex("9DA997"),
            Moss = Hex("7FA047"), Wood = Hex("8A6246"), DarkWood = Hex("5E4236"), Iron = Hex("6C7F96"), Paint = Hex("E4E3D0"), RedPaint = Hex("B8453F");

        public static void Build()
        {
            var random = new Random(7);
            var sectors = new MeshSculptor[Sectors];
            for (int i = 0; i < Sectors; i++) sectors[i] = new MeshSculptor { DetailScale = 0.8f };
            MeshSculptor At(float x, float z) => sectors[(int)(Mathf.Repeat(Mathf.Atan2(z, x) / (2 * Mathf.PI), 0.9999f) * Sectors)];

            int reach = Mathf.CeilToInt((LawnRadius + 14) / Tile);
            for (int i = -reach; i <= reach; i++)
            for (int j = -reach; j <= reach; j++)
            {
                float x = (i + 0.5f) * Tile, z = (j + 0.5f) * Tile, distance = Mathf.Sqrt(x * x + z * z);
                if (distance < LawnRadius || distance > LawnRadius + 13) continue;
                float depth = (distance - LawnRadius) / 13;
                double kind = random.NextDouble();
                MeshSculptor shape = At(x, z);
                if (depth < 0.16f && kind < 0.24) StoneBlock(shape, new Vector3(x, 0, z), random);
                else if (depth < 0.16f && kind < 0.29) Barrel(shape, new Vector3(x, 0, z));
                else if (depth < 0.16f && kind < 0.34) Target(shape, new Vector3(x, 0, z), Mathf.Atan2(-x, -z) * Mathf.Rad2Deg);
                else Hedge(shape, new Vector3(x, 0, z), 0.8f + depth * 2.2f + (float)random.NextDouble() * 0.7f, depth, random);
            }

            // Small things on the lawn. They are flat, because everybody walks over them.
            for (int i = 0; i < 260; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2, distance = Mathf.Sqrt((float)random.NextDouble()) * (LawnRadius - 1);
                var place = new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
                if (InPond(place, 0.9f)) continue;
                if (i % 9 == 0) Flowers(At(place.x, place.z), place, random);
                else if (i % 7 == 0) Pebble(At(place.x, place.z), place, random);
                else Tuft(At(place.x, place.z), place, random);
            }
            for (int i = 0; i < Sectors; i++) Save(sectors[i], "Garden_" + i);
            BuildMenuGarden();
        }

        /// <summary>A small clearing with a hedge behind the boss, seen from the front only.</summary>
        private static void BuildMenuGarden()
        {
            var random = new Random(21);
            var shape = new MeshSculptor { DetailScale = 0.8f };
            for (int i = -5; i < 5; i++)
            for (int j = -6; j < 13; j++)
            {
                float x = (i + 0.5f) * Tile, z = (j + 0.5f) * Tile;
                float depth = Mathf.Max((z - 6) / 9, (Mathf.Abs(x) - 4.4f) / 6);
                if (depth < 0) continue;
                Hedge(shape, new Vector3(x, 0, z), 0.9f + Mathf.Clamp01(depth) * 1.6f + (float)random.NextDouble() * 0.6f, Mathf.Clamp01(depth), random);
            }
            Target(shape, new Vector3(-3.4f, 0, 5.2f), 160);
            Barrel(shape, new Vector3(3.5f, 0, 5));
            StoneBlock(shape, new Vector3(3.6f, 0, 3), random);
            for (int i = 0; i < 26; i++)
            {
                var place = new Vector3((float)random.NextDouble() * 8 - 4, 0, (float)random.NextDouble() * 14 - 9);
                if (i % 5 == 0) Flowers(shape, place, random);
                else Tuft(shape, place, random);
            }
            Save(shape, "Garden_Menu");
        }

        private static bool InPond(Vector3 place, float margin)
        {
            foreach (Vector3 pond in Ponds)
                if (new Vector2(place.x - pond.x, place.z - pond.y).magnitude < pond.z + margin) return true;
            return false;
        }

        private static float Between(Random random, float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        /// <param name="depth">0 at the lawn, 1 far outside, where it is dark.</param>
        private static void Hedge(MeshSculptor shape, Vector3 foot, float height, float depth, Random random)
        {
            Color Dim(Color color) => Color.Lerp(color, Night, Mathf.Clamp01(depth * 1.15f) * 0.85f);
            var size = new Vector3(Tile * 0.98f, height, Tile * 0.98f);
            shape.Block(foot + Vector3.up * height / 2, size, 0, 0.18f, Dim(HedgeCore), Dim(Leaves[1]));
            int count = depth > 0.6f ? 22 : 54;
            for (int i = 0; i < count; i++)
            {
                // Two thirds of the leaves lie on top, the others hang at the side that faces the camera.
                bool top = i % 3 != 0;
                float x = Between(random, -0.55f, 0.55f) * Tile, turn = Between(random, -16, 16);
                Vector3 place = top ? new Vector3(x, height + Between(random, 0, 0.12f), Between(random, -0.55f, 0.55f) * Tile) : new Vector3(x, Between(random, 0.15f, 1) * height, -Tile * 0.5f - 0.03f);
                Quaternion tilt = Quaternion.Euler(top ? Between(random, -16, 4) : -74, top ? turn : Between(random, -12, 12), Between(random, -7, 7));
                Color color = Leaves[random.Next(Leaves.Length)];
                if (top && random.NextDouble() < 0.3) color = SunLeaf;
                shape.Leaf(foot + place, tilt, Between(random, 0.15f, 0.27f), Dim(color));
            }
        }

        private static void StoneBlock(MeshSculptor shape, Vector3 foot, Random random)
        {
            float height = Between(random, 0.6f, 1.1f);
            Color stone = Color.Lerp(StoneDark, StoneLight, (float)random.NextDouble());
            shape.Block(foot + Vector3.up * height / 2, new Vector3(Tile * 0.92f, height, Tile * 0.92f), Between(random, -4, 4), 0.12f, stone * 0.85f, stone);
            if (random.NextDouble() < 0.5) shape.Block(foot + new Vector3(0.25f, height + 0.17f, 0.2f), new Vector3(1.1f, 0.36f, 1), Between(random, -20, 20), 0.1f, StoneDark, StoneLight);
            for (int i = 0; i < 8; i++)
                shape.Leaf(foot + new Vector3(Between(random, -0.9f, 0.9f), height + 0.02f, Between(random, -0.9f, 0.1f)), Quaternion.Euler(-8, Between(random, 0, 90), 0), Between(random, 0.15f, 0.3f), Moss);
        }

        private static void Barrel(MeshSculptor shape, Vector3 foot)
        {
            var side = new[] { new Vector2(0.55f, 0), new Vector2(0.72f, 0.35f), new Vector2(0.76f, 0.65f), new Vector2(0.72f, 0.95f), new Vector2(0.58f, 1.3f), new Vector2(0.5f, 1.3f), new Vector2(0.48f, 1.2f), new Vector2(0, 1.2f) };
            shape.Lathe(side, Matrix4x4.Translate(foot), Wood, 14);
            foreach (float height in new[] { 0.3f, 0.95f })
                shape.Lathe(new[] { new Vector2(0.7f, height - 0.08f), new Vector2(0.77f, height - 0.06f), new Vector2(0.77f, height + 0.06f), new Vector2(0.7f, height + 0.08f) }, Matrix4x4.Translate(foot), Iron, 14);
        }

        /// <summary>A round archery target that leans back, with its face towards yaw.</summary>
        private static void Target(MeshSculptor shape, Vector3 foot, float yaw)
        {
            var place = Matrix4x4.TRS(foot + Vector3.up * 0.95f, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(52, 0, 0), Vector3.one);
            MeshSculptor Disc(float radius, float low, float high, Color color) =>
                shape.Lathe(new[] { new Vector2(0, low), new Vector2(radius * 0.97f, low), new Vector2(radius, high - 0.03f), new Vector2(radius * 0.96f, high), new Vector2(0, high) }, place, color, 20);
            Disc(1.05f, -0.3f, 0, DarkWood);
            Disc(1, 0, 0.05f, Paint);
            Disc(0.72f, 0.05f, 0.07f, RedPaint);
            Disc(0.46f, 0.07f, 0.09f, Paint);
            Disc(0.2f, 0.09f, 0.11f, RedPaint);
        }

        private static void Tuft(MeshSculptor shape, Vector3 place, Random random)
        {
            for (int i = 0; i < 4; i++)
                shape.Leaf(place + new Vector3(Between(random, -0.22f, 0.22f), 0.05f, Between(random, -0.14f, 0.14f)), Quaternion.Euler(-24, Between(random, -25, 25), 0),
                    Between(random, 0.09f, 0.17f), Color.Lerp(Hex("6F9A3C"), Hex("A9C654"), (float)random.NextDouble()));
        }

        private static void Pebble(MeshSculptor shape, Vector3 place, Random random)
        {
            float size = Between(random, 0.22f, 0.42f);
            shape.Block(place + Vector3.up * 0.02f, new Vector3(size * 1.3f, 0.1f, size), Between(random, 0, 90), 0.03f, StoneDark, StoneLight);
        }

        private static void Flowers(MeshSculptor shape, Vector3 place, Random random)
        {
            Color petal = random.Next(3) switch { 0 => Hex("F2EFE0"), 1 => Hex("8E7BE0"), _ => Hex("F2A441") };
            Tuft(shape, place, random);
            for (int i = 0; i < 3; i++)
            {
                Vector3 center = place + new Vector3(Between(random, -0.35f, 0.35f), 0.09f, Between(random, -0.3f, 0.3f));
                shape.Leaf(center, Quaternion.Euler(0, 0, 0), 0.085f, petal).Leaf(center + Vector3.up * 0.005f, Quaternion.Euler(0, 45, 0), 0.085f, petal)
                    .Leaf(center + Vector3.up * 0.015f, Quaternion.identity, 0.035f, Hex("FFD95A"));
            }
        }
    }
}
