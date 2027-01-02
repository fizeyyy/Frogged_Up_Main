using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static FroggedUp.EditorTools.PlaceholderArt;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// Draws all pictures of the user interface in the style of Referance/Artstyle and UI: cream panels cut by hand, flat colours, dark silhouettes in square badges.
    /// Shapes are distance functions; portraits are photographs of the models. White pictures are coloured by the Image that shows them.
    /// </summary>
    public static class UiArt
    {
        public const string Folder = "Assets/FrogGame3D/Art/UI/", IconFolder = "Assets/FrogGame3D/Art/Icons/";

        private static readonly Color Cream = Hex("FFFAEC"), Paper = Hex("E2D8B7"), PaperEdge = Hex("CDC09A"), Ink = Hex("3A2C26"), White = Color.white;

        [MenuItem("Frogged Up 3D/Rebuild UI Pictures")]
        public static void Build()
        {
            BuildFrames();
            BuildGlyphs();
            BuildPortraits();
            BuildShop();
            BuildTutorial();
        }

        /// <summary>The hand and the frame that show a new player what to tap.</summary>
        [MenuItem("Frogged Up 3D/Rebuild Tutorial Pictures")]
        public static void BuildTutorial()
        {
            Draw("Frame", 160, 160, 60, c =>
            {
                var half = new Vector2(80, 80);
                c.Fill(p => Box(p - half, new Vector2(78, 78), 34), Ink);
                c.Fill(p => Box(p - half, new Vector2(73, 73), 30), White);
                c.Cut(p => Box(p - half, new Vector2(61, 61), 20));
            });
            Draw("Hand", 200, 240, 0, c =>
            {
                float Shape(Vector2 p)
                {
                    // The index finger is at the edge, with three folded fingers beside it and the thumb low.
                    float finger = Line(p, new Vector2(66, 208), new Vector2(66, 90), 17), palm = Box(p - new Vector2(110, 76), new Vector2(60, 40), 24), thumb = Line(p, new Vector2(28, 92), new Vector2(66, 52), 14);
                    float knuckles = Mathf.Min(Line(p, new Vector2(98, 128), new Vector2(98, 90), 16), Mathf.Min(Line(p, new Vector2(129, 122), new Vector2(129, 90), 16), Line(p, new Vector2(157, 110), new Vector2(157, 86), 14)));
                    return Mathf.Min(Mathf.Min(finger, palm), Mathf.Min(thumb, knuckles));
                }
                c.Fill(p => Shape(p) - 11, Ink);
                c.Fill(p => Shape(p), Cream);
                c.Fill(p => Mathf.Min(Line(p, new Vector2(82, 128), new Vector2(82, 98), 3), Mathf.Min(Line(p, new Vector2(114, 124), new Vector2(114, 98), 3), Line(p, new Vector2(144, 114), new Vector2(144, 94), 3))), Ink);
                c.Fill(p => Box(p - new Vector2(112, 20), new Vector2(54, 16), 9), Ink);
                c.Fill(p => Box(p - new Vector2(112, 21), new Vector2(45, 8), 5), Hex("E8382E"));
            });
            AssetDatabase.SaveAssets();
        }

        /// <summary>Everything the menu pages show. Photographs the main frog in every cosmetic, so run it again after adding or changing one.</summary>
        [MenuItem("Frogged Up 3D/Rebuild Shop Pictures")]
        public static void BuildShop()
        {
            BuildShopGlyphs();
            BuildCosmetics();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- frames

        private static void BuildFrames()
        {
            var half = new Vector2(80, 80);
            // White border around a beige field.
            Draw("Panel", 160, 160, 60, c =>
            {
                c.Fill(p => Box(p - half, half - Vector2.one * 2, 46), Hex("D9CDA9"));
                c.Fill(p => Box(p - half - new Vector2(0, 4), new Vector2(78, 74), 46), Cream);
                c.Fill(p => Box(p - half - new Vector2(0, 3), new Vector2(62, 59), 30), PaperEdge);
                c.Fill(p => Box(p - half - new Vector2(0, 1), new Vector2(62, 57), 30), Paper);
            });
            // Coloured by the image: a flat plate, one with a dark lower edge, and one with a frame.
            Draw("Plate", 96, 96, 34, c => c.Fill(p => Box(p - half * 0.6f, half * 0.6f - Vector2.one, 24), White));
            Draw("Badge", 96, 96, 34, c =>
            {
                c.Fill(p => Box(p - half * 0.6f, half * 0.6f - Vector2.one, 24), Hex("B4B4B4"));
                c.Fill(p => Box(p - half * 0.6f - new Vector2(0, 4), new Vector2(47, 43), 24), White);
            });
            Draw("Button", 160, 160, 60, c =>
            {
                c.Fill(p => Box(p - half, half - Vector2.one, 40), Hex("6E8062"));
                c.Fill(p => Box(p - half - new Vector2(0, 7), new Vector2(68, 62), 30), Hex("E3E3E3"));
                c.Fill(p => Mathf.Max(Box(p - half - new Vector2(0, 7), new Vector2(68, 62), 30), 84 - p.y), White);
            });
            Bar("Bar_Boss", 840, 56, 16);
            Bar("Bar_Experience", 470, 54, 16);
            Bar("Bar_Health", 170, 32, 7);
            Draw("Drop", 160, 160, 0, c =>
            {
                // A drop: a circle with one pulled-out corner.
                float Shape(Vector2 p, float grow) => Mathf.Min(Circle(p, new Vector2(74, 74), 62 + grow), Box(p - new Vector2(112, 112), new Vector2(26 + grow, 26 + grow), 8)) ;
                c.Fill(p => Mathf.Min(Shape(p, 8), Circle(p, new Vector2(84, 84), 66)), Cream);
                c.Fill(p => Shape(p, 0), White);
            });
            // Hits on the hero: a jagged white star with a dark red rim.
            Draw("Burst", 256, 256, 0, c =>
            {
                Vector2[] rim = Star(11, 124, 82, 0.13f), inner = Star(11, 106, 72, 0.13f);
                var middle = new Vector2(128, 128);
                c.Fill(p => Polygon(p - middle, rim), Hex("4A1A1C"));
                c.Fill(p => Polygon(p - middle, inner), Hex("FFF6EE"));
            });
            Draw("Stick", 256, 256, 0, c =>
            {
                c.Fill(p => Circle(p, new Vector2(128, 128), 126), new Color(1, 0.98f, 0.92f, 0.85f));
                c.Cut(p => Circle(p, new Vector2(128, 128), 108));
                c.Fill(p => Circle(p, new Vector2(128, 128), 108), new Color(0.1f, 0.16f, 0.16f, 0.35f));
            });
            Draw("Knob", 160, 160, 0, c =>
            {
                c.Fill(p => Circle(p, new Vector2(80, 80), 78), PaperEdge);
                c.Fill(p => Circle(p, new Vector2(80, 84), 73), Cream);
                c.Fill(p => Circle(p, new Vector2(80, 83), 54), Paper);
            });
            Draw("Pointer", 160, 160, 0, c =>
            {
                Vector2[] arrow = { new Vector2(0, 58), new Vector2(54, -14), new Vector2(24, -14), new Vector2(24, -52), new Vector2(-24, -52), new Vector2(-24, -14), new Vector2(-54, -14) };
                var middle = new Vector2(80, 78);
                c.Fill(p => Polygon(p - middle, arrow) - 18, Ink);
                c.Fill(p => Polygon(p - middle, arrow) - 9, Cream);
                c.Fill(p => Polygon(p - middle, arrow), White);
            });
        }

        /// <summary>Drawn at the size it is shown, because a filled image cannot be stretched by its corners.</summary>
        private static void Bar(string name, int width, int height, float round)
        {
            var half = new Vector2(width, height) / 2;
            Draw(name, width, height, 0, c =>
            {
                c.Fill(p => Box(p - half, half - Vector2.one * 0.5f, round), Hex("D0D0D0"));
                c.Fill(p => Mathf.Max(Box(p - half, half - Vector2.one * 0.5f, round), height * 0.24f - p.y), White);
            });
        }

        // ---------------------------------------------------------------- glyphs, from -1 to 1 with y up

        private static float Sword(Vector2 p, float angle, float size = 1)
        {
            p = Turn(p, angle) / size;
            float blade = Polygon(p, new Vector2(-0.15f, -0.2f), new Vector2(0.15f, -0.2f), new Vector2(0.15f, 0.66f), new Vector2(0, 0.9f), new Vector2(-0.15f, 0.66f));
            float guard = Line(p, new Vector2(-0.34f, -0.32f), new Vector2(0.34f, -0.32f), 0.1f);
            return Mathf.Min(Mathf.Min(blade, guard), Mathf.Min(Line(p, new Vector2(0, -0.4f), new Vector2(0, -0.74f), 0.08f), Circle(p, new Vector2(0, -0.82f), 0.13f))) * size;
        }

        private static float CrossedSwords(Vector2 p)
        {
            float front = Sword(p, 42), back = Sword(p, -42);
            return Mathf.Min(front, Mathf.Max(back, 0.07f - front));
        }

        private static float Ring(Vector2 p, Vector2 center, float radius, float width) => Mathf.Abs(Circle(p, center, radius)) - width;

        private static float Bolt(Vector2 p) => Polygon(p, new Vector2(0.18f, 0.88f), new Vector2(-0.52f, -0.1f), new Vector2(-0.06f, -0.1f), new Vector2(-0.24f, -0.88f), new Vector2(0.52f, 0.2f), new Vector2(0.06f, 0.2f)) - 0.03f;

        private static float Chevrons(Vector2 p, int count)
        {
            float distance = 9;
            for (int i = 0; i < count; i++)
            {
                float y = (i - (count - 1) / 2f) * 0.52f;
                distance = Mathf.Min(distance, Mathf.Min(Line(p, new Vector2(-0.52f, y - 0.24f), new Vector2(0, y + 0.22f), 0.13f), Line(p, new Vector2(0.52f, y - 0.24f), new Vector2(0, y + 0.22f), 0.13f)));
            }
            return distance;
        }

        private static float Shuriken(Vector2 p, Vector2 center, float size) =>
            Mathf.Max(Polygon((p - center) / size, Star(4, 0.9f, 0.32f, 0.2f)), -Circle((p - center) / size, Vector2.zero, 0.14f)) * size;

        private static float Whirl(Vector2 p)
        {
            float distance = 9;
            for (int i = 0; i < 3; i++) distance = Mathf.Min(distance, Sword(Turn(p, i * 120) - new Vector2(0.3f, 0.2f), 28, 0.62f));
            return distance;
        }

        private static float Frog(Vector2 p)
        {
            float head = Circle(new Vector2(p.x * 0.8f, p.y * 1.15f), new Vector2(0, -0.2f), 0.62f), eyes = Circle(new Vector2(Mathf.Abs(p.x), p.y), new Vector2(0.4f, 0.42f), 0.27f);
            float pupils = Circle(new Vector2(Mathf.Abs(p.x), p.y), new Vector2(0.4f, 0.45f), 0.12f), mouth = Mathf.Max(Ring(p, new Vector2(0, 0.1f), 0.48f, 0.045f), p.y + 0.16f);
            return Mathf.Max(Mathf.Max(Mathf.Min(head, eyes), -pupils), -mouth);
        }

        private static void BuildGlyphs()
        {
            void Glyph(string name, Func<Vector2, float> shape, Color? color = null) =>
                Draw(name, 192, 192, 0, c => c.Fill(p => shape((p - Vector2.one * 96) / 90) * 90, color ?? Ink), IconFolder);

            Glyph("Glyph_Sword", p => Sword(p, 42, 1.08f));
            Glyph("Glyph_Swords", CrossedSwords);
            Glyph("Glyph_SwordsWhite", CrossedSwords, Cream);
            Glyph("Glyph_Tongue", p => Mathf.Min(Mathf.Min(Line(p, new Vector2(-0.72f, -0.62f), new Vector2(-0.2f, -0.5f), 0.17f), Line(p, new Vector2(-0.2f, -0.5f), new Vector2(0.16f, 0.02f), 0.16f)),
                Mathf.Min(Line(p, new Vector2(0.16f, 0.02f), new Vector2(0.48f, 0.44f), 0.17f), Circle(p, new Vector2(0.52f, 0.48f), 0.34f))));
            Glyph("Glyph_Chains", p =>
            {
                Vector2 a = new Vector2(-0.62f, -0.5f), b = new Vector2(-0.05f, 0.5f), d = new Vector2(0.62f, -0.3f);
                return Mathf.Min(Mathf.Min(Line(p, a, b, 0.09f), Line(p, b, d, 0.09f)), Mathf.Min(Circle(p, a, 0.27f), Mathf.Min(Circle(p, b, 0.27f), Circle(p, d, 0.27f))));
            });
            Glyph("Glyph_Shuriken", p => Shuriken(p, Vector2.zero, 1.02f));
            Glyph("Glyph_Shurikens", p => Mathf.Min(Shuriken(p, new Vector2(-0.42f, -0.36f), 0.55f), Mathf.Min(Shuriken(p, new Vector2(0.46f, -0.28f), 0.5f), Shuriken(p, new Vector2(0.02f, 0.48f), 0.5f))));
            Glyph("Glyph_Bomb", p =>
            {
                float body = Mathf.Max(Circle(p, new Vector2(-0.12f, -0.2f), 0.6f), -Mathf.Max(Ring(p, new Vector2(-0.12f, -0.2f), 0.4f, 0.05f), Mathf.Max(p.x + 0.2f, -0.14f - p.y)));
                float fuse = Mathf.Min(Line(p, new Vector2(0.26f, 0.26f), new Vector2(0.38f, 0.4f), 0.15f), Line(p, new Vector2(0.38f, 0.42f), new Vector2(0.56f, 0.6f), 0.05f));
                return Mathf.Min(body, Mathf.Min(fuse, Polygon(p - new Vector2(0.64f, 0.68f), Star(6, 0.27f, 0.12f, 0))));
            });
            Glyph("Glyph_Frost", p =>
            {
                float distance = 9;
                for (int i = 0; i < 6; i++)
                {
                    Vector2 q = Turn(p, i * 60);
                    q.x = Mathf.Abs(q.x);
                    distance = Mathf.Min(distance, Mathf.Min(Line(q, Vector2.zero, new Vector2(0, 0.82f), 0.075f), Line(q, new Vector2(0, 0.42f), new Vector2(0.22f, 0.64f), 0.06f)));
                }
                return distance;
            });
            Glyph("Glyph_Knockback", p => Mathf.Min(Polygon(p, new Vector2(-0.1f, 0.2f), new Vector2(0.2f, 0.2f), new Vector2(0.2f, 0.56f), new Vector2(0.84f, 0), new Vector2(0.2f, -0.56f), new Vector2(0.2f, -0.2f), new Vector2(-0.1f, -0.2f)) - 0.04f,
                Mathf.Min(Line(p, new Vector2(-0.8f, 0), new Vector2(-0.36f, 0), 0.1f), Mathf.Min(Line(p, new Vector2(-0.66f, 0.38f), new Vector2(-0.22f, 0.38f), 0.08f), Line(p, new Vector2(-0.66f, -0.38f), new Vector2(-0.22f, -0.38f), 0.08f)))));
            Glyph("Glyph_Area", p => Mathf.Min(Circle(p, Vector2.zero, 0.24f), Mathf.Min(Ring(p, Vector2.zero, 0.5f, 0.07f), Ring(p, Vector2.zero, 0.82f, 0.08f))));
            Glyph("Glyph_Heart", p =>
            {
                var q = new Vector2(Mathf.Abs(p.x), p.y);
                return Mathf.Min(Circle(q, new Vector2(0.36f, 0.26f), 0.42f), Polygon(q, new Vector2(-0.1f, 0.34f), new Vector2(0.2f, 0.34f), new Vector2(0.69f, 0), new Vector2(0, -0.78f), new Vector2(-0.1f, -0.7f)));
            });
            Glyph("Glyph_Bolt", Bolt);
            Glyph("Glyph_Critical", p =>
            {
                var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
                if (q.y > q.x) q = new Vector2(q.y, q.x);
                return Mathf.Min(Circle(p, Vector2.zero, 0.15f), Mathf.Min(Ring(p, Vector2.zero, 0.56f, 0.09f), Line(q, new Vector2(0.44f, 0), new Vector2(0.86f, 0), 0.08f)));
            });
            Glyph("Glyph_Range", p => Mathf.Min(Sword(p + new Vector2(0.2f, 0.2f), 42, 0.8f), Mathf.Max(Ring(p, new Vector2(-0.75f, -0.75f), 1.5f, 0.08f), -Mathf.Min(p.x + 0.2f, p.y + 0.2f))));
            Glyph("Glyph_Speed", p => Chevrons(Turn(p, 90), 3));
            Glyph("Glyph_Training", p => Chevrons(p, 2));
            Glyph("Glyph_Frenzy", p =>
            {
                float flame = Mathf.Min(Circle(p, new Vector2(0, -0.3f), 0.52f), Polygon(p, new Vector2(-0.51f, -0.22f), new Vector2(-0.44f, 0.36f), new Vector2(-0.2f, 0.12f), new Vector2(0.08f, 0.9f), new Vector2(0.3f, 0.3f), new Vector2(0.51f, -0.22f)));
                return Mathf.Max(flame, -Mathf.Min(Circle(p, new Vector2(0, -0.42f), 0.22f), Polygon(p, new Vector2(-0.21f, -0.38f), new Vector2(0.04f, 0.08f), new Vector2(0.21f, -0.38f))));
            });
            Glyph("Glyph_Clock", p => Mathf.Min(Ring(p, Vector2.zero, 0.7f, 0.11f), Mathf.Min(Line(p, Vector2.zero, new Vector2(0, 0.42f), 0.08f), Line(p, Vector2.zero, new Vector2(0.28f, -0.14f), 0.08f))));
            Glyph("Glyph_Hourglass", p =>
            {
                var q = new Vector2(p.x, Mathf.Abs(p.y));
                return Mathf.Min(Line(q, new Vector2(-0.5f, 0.8f), new Vector2(0.5f, 0.8f), 0.1f), Polygon(q, new Vector2(-0.44f, 0.72f), new Vector2(0.44f, 0.72f), new Vector2(0.4f, 0.42f), new Vector2(0.07f, 0), new Vector2(-0.07f, 0), new Vector2(-0.4f, 0.42f)));
            });
            Glyph("Glyph_Blades", Whirl);
            Glyph("Glyph_Horn", p =>
            {
                float horn = Polygon(p, new Vector2(-0.86f, -0.32f), new Vector2(-0.72f, -0.52f), new Vector2(0.34f, -0.42f), new Vector2(-0.1f, 0.52f)) - 0.04f;
                float rays = Mathf.Min(Line(p, new Vector2(0.42f, 0.12f), new Vector2(0.8f, 0.24f), 0.08f), Mathf.Min(Line(p, new Vector2(0.22f, 0.46f), new Vector2(0.46f, 0.78f), 0.08f), Line(p, new Vector2(0.54f, -0.22f), new Vector2(0.86f, -0.26f), 0.08f)));
                return Mathf.Min(horn, rays);
            });
            Glyph("Glyph_Frogs", Frog);
            Glyph("Glyph_Snack", p =>
            {
                var q = new Vector2(Mathf.Abs(p.x), p.y);
                float body = Mathf.Max(Circle(new Vector2(p.x * 1.25f, p.y), new Vector2(0, -0.18f), 0.52f), 0.035f - q.x);
                float legs = Mathf.Min(Line(q, new Vector2(0.3f, 0.08f), new Vector2(0.72f, 0.3f), 0.06f), Mathf.Min(Line(q, new Vector2(0.4f, -0.18f), new Vector2(0.8f, -0.18f), 0.06f), Line(q, new Vector2(0.3f, -0.42f), new Vector2(0.7f, -0.68f), 0.06f)));
                return Mathf.Min(Mathf.Min(body, legs), Mathf.Min(Circle(p, new Vector2(0, 0.5f), 0.25f), Line(q, new Vector2(0.1f, 0.66f), new Vector2(0.3f, 0.86f), 0.045f)));
            });
            Draw("Coin", 192, 192, 0, c =>
            {
                CoinAt(c, new Vector2(96, 96), 1);
            }, IconFolder);
        }

        // ---------------------------------------------------------------- shop

        private static void BuildShopGlyphs()
        {
            void Glyph(string name, Func<Vector2, float> shape, Color? color = null) =>
                Draw(name, 192, 192, 0, c => c.Fill(p => shape((p - Vector2.one * 96) / 90) * 90, color ?? Ink), IconFolder);

            float Lock(Vector2 p)
            {
                float shackle = Mathf.Max(Ring(p, new Vector2(0, 0.26f), 0.36f, 0.1f), 0.2f - p.y);
                float legs = Line(new Vector2(Mathf.Abs(p.x), p.y), new Vector2(0.36f, 0.28f), new Vector2(0.36f, 0), 0.1f);
                float hole = Mathf.Min(Circle(p, new Vector2(0, -0.28f), 0.12f), Line(p, new Vector2(0, -0.3f), new Vector2(0, -0.5f), 0.06f));
                return Mathf.Min(Mathf.Min(shackle, legs), Mathf.Max(Box(p - new Vector2(0, -0.38f), new Vector2(0.62f, 0.44f), 0.14f), -hole));
            }
            Glyph("Glyph_Lock", Lock, Cream);
            // For light backgrounds.
            Glyph("Glyph_LockDark", Lock);
            // A film with a play button: watch an ad.
            Glyph("Glyph_Video", p => Mathf.Max(Box(p, new Vector2(0.88f, 0.64f), 0.2f), 0.04f - Polygon(p, new Vector2(-0.24f, 0.36f), new Vector2(-0.24f, -0.36f), new Vector2(0.4f, 0))), White);
            Glyph("Glyph_Check", p => Mathf.Min(Line(p, new Vector2(-0.6f, -0.02f), new Vector2(-0.18f, -0.46f), 0.17f), Line(p, new Vector2(-0.18f, -0.46f), new Vector2(0.62f, 0.46f), 0.17f)), White);
            Glyph("Glyph_Close", p => Mathf.Min(Line(p, new Vector2(-0.52f, -0.52f), new Vector2(0.52f, 0.52f), 0.17f), Line(p, new Vector2(-0.52f, 0.52f), new Vector2(0.52f, -0.52f), 0.17f)), Cream);
            // Shown in the colour of the trail it stands for.
            Glyph("Glyph_Slash", p => Mathf.Max(Circle(p, new Vector2(-0.12f, -0.12f), 0.92f), -Circle(p, new Vector2(-0.42f, -0.36f), 0.86f)), White);
            Glyph("Glyph_Shop", p =>
            {
                float bag = Polygon(p, new Vector2(-0.6f, 0.3f), new Vector2(0.6f, 0.3f), new Vector2(0.72f, -0.72f), new Vector2(-0.72f, -0.72f)) - 0.08f;
                float handle = Mathf.Max(Ring(p, new Vector2(0, 0.38f), 0.32f, 0.08f), 0.3f - p.y);
                return Mathf.Min(bag, handle);
            });
            Glyph("Glyph_Upgrade", p => Mathf.Min(Polygon(p, new Vector2(0, 0.86f), new Vector2(0.74f, 0.08f), new Vector2(0.3f, 0.08f), new Vector2(0.3f, -0.36f), new Vector2(-0.3f, -0.36f), new Vector2(-0.3f, 0.08f), new Vector2(-0.74f, 0.08f)) - 0.03f,
                Line(p, new Vector2(-0.24f, -0.7f), new Vector2(0.24f, -0.7f), 0.1f)));
            Glyph("Glyph_Hat", p => Mathf.Min(Line(p, new Vector2(-0.76f, -0.42f), new Vector2(0.76f, -0.42f), 0.14f),
                Mathf.Max(Box(p - new Vector2(0, 0.12f), new Vector2(0.44f, 0.52f), 0.16f), -Box(p - new Vector2(0, -0.12f), new Vector2(0.6f, 0.06f), 0.01f))));
            Glyph("Glyph_Cape", p => Mathf.Min(Mathf.Max(Polygon(p, new Vector2(-0.28f, 0.6f), new Vector2(0.28f, 0.6f), new Vector2(0.72f, -0.78f), new Vector2(0.3f, -0.6f), new Vector2(0, -0.8f), new Vector2(-0.3f, -0.6f), new Vector2(-0.72f, -0.78f)) - 0.04f,
                -Mathf.Min(Line(p, new Vector2(-0.14f, 0.14f), new Vector2(-0.26f, -0.44f), 0.04f), Line(p, new Vector2(0.14f, 0.14f), new Vector2(0.26f, -0.44f), 0.04f))), Line(p, new Vector2(-0.3f, 0.7f), new Vector2(0.3f, 0.7f), 0.13f)));

            Draw("Diamond", 192, 192, 0, c => Gem(c, new Vector2(96, 96), 1), IconFolder);
            Draw("Offer_Gift", 192, 192, 0, c =>
            {
                c.Fill(p => Box(p - new Vector2(96, 74), new Vector2(76, 62), 14), Hex("7C2A2E"));
                c.Fill(p => Box(p - new Vector2(96, 74), new Vector2(68, 54), 10), Hex("F05353"));
                c.Fill(p => Box(p - new Vector2(96, 126), new Vector2(86, 26), 12), Hex("7C2A2E"));
                c.Fill(p => Box(p - new Vector2(96, 126), new Vector2(78, 18), 8), Hex("FF7A70"));
                c.Fill(p => Box(p - new Vector2(96, 82), new Vector2(15, 62), 2), Hex("FFD54A"));
                foreach (int side in new[] { -1, 1 })
                {
                    c.Fill(p => Ring(p, new Vector2(96 + side * 28, 160), 19, 13), Hex("8A5A1E"));
                    c.Fill(p => Ring(p, new Vector2(96 + side * 28, 160), 19, 7), Hex("FFD54A"));
                }
            }, IconFolder);
            Draw("Offer_CoinsSmall", 192, 192, 0, c =>
            {
                CoinAt(c, new Vector2(62, 74), 0.6f);
                CoinAt(c, new Vector2(130, 74), 0.6f);
                CoinAt(c, new Vector2(96, 124), 0.6f);
            }, IconFolder);
            Draw("Offer_CoinsLarge", 192, 192, 0, c =>
            {
                for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row; i++) CoinAt(c, new Vector2(96 + (i - (2 - row) / 2f) * 52, 48 + row * 44), 0.46f);
            }, IconFolder);
            Draw("Offer_Diamonds", 192, 192, 0, c =>
            {
                Gem(c, new Vector2(56, 78), 0.56f);
                Gem(c, new Vector2(138, 78), 0.56f);
                Gem(c, new Vector2(96, 118), 0.7f);
            }, IconFolder);
        }

        private static void CoinAt(Canvas c, Vector2 middle, float size)
        {
            c.Fill(p => Circle(p, middle, 90 * size), Hex("8A5A1E"));
            c.Fill(p => Circle(p, middle + Vector2.up * 4 * size, 78 * size), Hex("FFC93C"));
            c.Fill(p => Circle(p, middle + Vector2.up * 4 * size, 58 * size), Hex("E9A227"));
            c.Fill(p => Frog((p - middle - Vector2.up * 3 * size) / (56 * size)) * 56 * size, Hex("FFE38A"));
        }

        private static void Gem(Canvas c, Vector2 middle, float size)
        {
            Vector2 At(float x, float y) => middle + new Vector2(x, y) * size;
            void Facet(string color, params Vector2[] corners) => c.Fill(p => Polygon(p, corners) - 0.6f, Hex(color));
            Vector2 left = At(-78, 20), right = At(78, 20), topLeft = At(-44, 62), topRight = At(44, 62), bottom = At(0, -72), innerLeft = At(-34, 20), innerRight = At(34, 20), top = At(0, 62);
            c.Fill(p => Polygon(p, left, topLeft, topRight, right, bottom) - 11 * size, Hex("1C4E86"));
            Facet("8FE3FF", left, topLeft, innerLeft);
            Facet("C9F4FF", topLeft, top, innerLeft);
            Facet("F0FCFF", innerLeft, top, innerRight);
            Facet("A8EBFF", top, topRight, innerRight);
            Facet("5CC6F5", innerRight, topRight, right);
            Facet("4DB8F0", left, innerLeft, bottom);
            Facet("7ED7FB", innerLeft, innerRight, bottom);
            Facet("2F92DC", innerRight, right, bottom);
        }

        /// <summary>Photographs of the main frog for skins, hats and capes. Blades use a glyph in their colour.</summary>
        private static void BuildCosmetics()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ProgressionConfig"))
            {
                var config = AssetDatabase.LoadAssetAtPath<ProgressionConfig>(AssetDatabase.GUIDToAssetPath(guid));
                CosmeticData Plain(CosmeticSlot slot) => config.cosmetics.Find(item => item.slot == slot && item.startsOwned);
                foreach (CosmeticData item in config.cosmetics)
                {
                    if (item.slot == CosmeticSlot.Blade) continue;
                    CosmeticData Pick(CosmeticSlot slot) => item.slot == slot ? item : Plain(slot);
                    void Dress(GameObject hero) => hero.GetComponent<HeroOutfit>().Wear(config.ranks[0].look, Pick(CosmeticSlot.Skin), Pick(CosmeticSlot.Hat), Pick(CosmeticSlot.Cape), Pick(CosmeticSlot.Blade));
                    string picture = "Shop_" + item.name;
                    if (item.slot == CosmeticSlot.Skin) Photograph(picture, "Hero", new Vector3(0, 1.32f, 0), 1.08f, 158, 10, Dress);
                    else if (item.slot == CosmeticSlot.Hat) Photograph(picture, "Hero", new Vector3(0, 1.98f, 0), 0.9f, 158, 10, Dress);
                    else Photograph(picture, "Hero", new Vector3(0, 1.2f, 0), 1.1f, 336, 10, Dress);
                    item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + picture + ".png");
                    EditorUtility.SetDirty(item);
                }
            }
        }

        // ---------------------------------------------------------------- portraits

        private static void BuildPortraits()
        {
            Photograph("Portrait_Hero", "Hero", new Vector3(0, 1.16f, 0), 0.92f, 158, 10);
            foreach (string helper in new[] { "Common", "Speed", "Rage", "Golden", "Magic" })
                Photograph("Portrait_" + helper, "Helpers/" + helper + "Frog", new Vector3(0, helper == "Magic" ? 0.86f : 0.68f, 0), helper == "Magic" ? 0.92f : 0.78f, 162, 12);
            Photograph("Bug", "NormalBug", new Vector3(0, 0.74f, 0), 0.86f, 153, 12);
            Photograph("Pearl", "Pearl", new Vector3(0, 0.1f, 0), 0.3f, 180, 30);
        }

        private static void Photograph(string name, string prefab, Vector3 middle, float size, float yaw, float pitch, Action<GameObject> prepare = null)
        {
            const int Side = 256;
            var stage = new Vector3(500, 0, 500);
            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FrogGame3D/Prefabs/" + prefab + ".prefab"), stage, Quaternion.Euler(0, yaw, 0));
            prepare?.Invoke(model);
            foreach (Renderer item in model.GetComponentsInChildren<Renderer>())
                if (item.name == "Blob" || item.transform.parent != null && item.transform.parent.name == "Tongue" || !(item is MeshRenderer)) item.enabled = false;
            var camera = new GameObject("Photographer").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size;
            camera.clearFlags = CameraClearFlags.SolidColor;
            Quaternion rotation = Quaternion.Euler(pitch, 0, 0);
            camera.transform.SetPositionAndRotation(stage + middle - rotation * Vector3.forward * 10, rotation);
            var target = new RenderTexture(Side, Side, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, false);
            camera.targetTexture = target;

            Color[] Shoot(Color background)
            {
                camera.backgroundColor = background;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Side, Side), 0, 0);
                RenderTexture.active = null;
                return picture.GetPixels();
            }

            // The difference between a black and a white background shows how transparent a pixel is.
            Color[] dark = Shoot(Color.black), bright = Shoot(Color.white);
            for (int i = 0; i < dark.Length; i++)
            {
                float alpha = Mathf.Clamp01(1 - (bright[i].g - dark[i].g));
                dark[i] = alpha < 0.01f ? Color.clear : new Color(dark[i].r / alpha, dark[i].g / alpha, dark[i].b / alpha, alpha);
            }
            picture.SetPixels(dark);
            Store(picture, IconFolder + name + ".png", 0);
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(model);
            UnityEngine.Object.DestroyImmediate(target);
        }

        // ---------------------------------------------------------------- drawing

        private static Vector2 Turn(Vector2 p, float degrees)
        {
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad), cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            return new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
        }

        private static float Circle(Vector2 p, Vector2 center, float radius) => (p - center).magnitude - radius;

        private static float Box(Vector2 p, Vector2 half, float round)
        {
            var q = new Vector2(Mathf.Abs(p.x) - half.x + round, Mathf.Abs(p.y) - half.y + round);
            return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - round;
        }

        private static float Line(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            float along = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return (p - a - (b - a) * along).magnitude - radius;
        }

        private static Vector2[] Star(int points, float outer, float inner, float twist)
        {
            var star = new Vector2[points * 2];
            for (int i = 0; i < star.Length; i++)
            {
                float angle = Mathf.PI * i / points + (i % 2) * twist, radius = i % 2 == 0 ? outer : inner;
                star[i] = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
            }
            return star;
        }

        private static float Polygon(Vector2 p, params Vector2[] corners)
        {
            float distance = float.MaxValue, sign = 1;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                Vector2 edge = corners[j] - corners[i], offset = p - corners[i];
                distance = Mathf.Min(distance, (offset - edge * Mathf.Clamp01(Vector2.Dot(offset, edge) / edge.sqrMagnitude)).sqrMagnitude);
                bool above = p.y >= corners[i].y, below = p.y < corners[j].y, left = edge.x * offset.y > edge.y * offset.x;
                if (above && below && left || !above && !below && !left) sign = -sign;
            }
            return sign * Mathf.Sqrt(distance);
        }

        private class Canvas
        {
            public readonly int Width, Height;
            public readonly Color[] Pixels;
            /// <summary>How many pixels an outline strays from its exact shape, and how much each layer strays on its own.</summary>
            public float Wobble, LayerWobble;
            private readonly float seed;
            private int layer;

            public Canvas(int width, int height, float wobbleSeed)
            {
                seed = wobbleSeed;
                Width = width;
                Height = height;
                Pixels = new Color[width * height];
            }

            /// <summary>Paints everything where the distance, in pixels, is below zero.</summary>
            public void Fill(Func<Vector2, float> distance, Color color) => Paint(distance, (under, cover) =>
            {
                float added = color.a * cover, alpha = added + under.a * (1 - added);
                if (alpha <= 0) return Color.clear;
                Color mixed = (color * added + under * (under.a * (1 - added))) / alpha;
                mixed.a = alpha;
                return mixed;
            });

            public void Cut(Func<Vector2, float> distance) => Paint(distance, (under, cover) => new Color(under.r, under.g, under.b, under.a * (1 - cover)));

            private void Paint(Func<Vector2, float> distance, Func<Color, float, Color> mix)
            {
                layer++;
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var point = new Vector2(x + 0.5f, y + 0.5f);
                    point += Stray(point, seed) * Wobble + Stray(point, seed + layer * 7.3f) * LayerWobble;
                    float cover = Mathf.Clamp01(0.5f - distance(point));
                    if (cover > 0) Pixels[y * Width + x] = mix(Pixels[y * Width + x], cover);
                }
            }
        }

        private const float WobbleLength = 46;

        /// <summary>A smooth direction from -1 to 1 that changes slowly over the picture.</summary>
        private static Vector2 Stray(Vector2 p, float seed) => new Vector2(
            Mathf.PerlinNoise(p.x / WobbleLength + seed, p.y / WobbleLength + 3.7f) * 2 - 1,
            Mathf.PerlinNoise(p.x / WobbleLength + 91.3f, p.y / WobbleLength + seed) * 2 - 1);

        /// <param name="border">Pixels at each side that keep their size when the picture is stretched.</param>
        private static void Draw(string name, int width, int height, int border, Action<Canvas> paint, string folder = Folder)
        {
            float seed = 0;
            foreach (char letter in name) seed = (seed * 31 + letter) % 97;
            bool frame = border > 0;
            // Bars are thin and lie on top of each other, so they stay calmer.
            float wobble = height < 64 ? 1.5f : frame ? 5 : 6;
            var canvas = new Canvas(width, height, seed + 0.37f) { Wobble = wobble, LayerWobble = frame ? 2.5f : 0 };
            paint(canvas);
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            picture.SetPixels(canvas.Pixels);
            Store(picture, folder + name + ".png", border);
        }

        private static void Store(Texture2D picture, string path, int border)
        {
            File.WriteAllBytes(path, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = Vector4.one * border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
