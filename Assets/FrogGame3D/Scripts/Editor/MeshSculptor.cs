using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// Joins simple round shapes into one coloured mesh, so that a placeholder character costs a single draw call.
    /// Colours are stored in the vertices; alpha below 1 marks parts that flap.
    /// </summary>
    public class MeshSculptor
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> triangles = new List<int>();

        /// <summary>Below 1 makes every following shape simpler, for characters that appear in large numbers.</summary>
        public float DetailScale { get; set; } = 1;

        public MeshSculptor Ball(Vector3 center, Vector3 radii, Color color, Vector3 euler = default, int detail = 12)
        {
            detail = Mathf.Max(5, Mathf.RoundToInt(detail * DetailScale));
            int rings = Mathf.Max(4, detail * 2 / 3);
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float angle = Mathf.PI * i / rings;
                profile[i] = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            }
            return Lathe(profile, Matrix4x4.TRS(center, Quaternion.Euler(euler), radii), color, detail);
        }

        /// <summary>A rounded stick between two points.</summary>
        public MeshSculptor Stick(Vector3 from, Vector3 to, float startRadius, float endRadius, Color color, int detail = 8)
        {
            detail = Mathf.Max(4, Mathf.RoundToInt(detail * DetailScale));
            float length = (to - from).magnitude;
            var profile = new[]
            {
                new Vector2(0, -startRadius * 0.6f), new Vector2(startRadius * 0.8f, -startRadius * 0.3f), new Vector2(startRadius, 0),
                new Vector2(endRadius, length), new Vector2(endRadius * 0.8f, length + endRadius * 0.3f), new Vector2(0, length + endRadius * 0.6f)
            };
            return Lathe(profile, Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one), color, detail);
        }

        /// <summary>A flat wing. It flaps more the further a vertex is from the centre line.</summary>
        public MeshSculptor Wing(Vector3 center, Vector3 radii, float yaw, Color color)
        {
            int start = vertices.Count;
            Ball(center, radii, color, new Vector3(0, yaw, 0), 10);
            float widest = 0;
            for (int i = start; i < vertices.Count; i++) widest = Mathf.Max(widest, Mathf.Abs(vertices[i].x));
            for (int i = start; i < vertices.Count; i++)
            {
                Color flapping = colors[i];
                flapping.a = 1 - Mathf.Abs(vertices[i].x) / widest;
                colors[i] = flapping;
            }
            return this;
        }

        /// <summary>Turns a profile of (radius, height) points, from bottom to top, around the y axis.</summary>
        public MeshSculptor Lathe(Vector2[] profile, Matrix4x4 place, Color color, int segments = 12, float sweep = 360)
        {
            int start = vertices.Count, row = segments + 1;
            Matrix4x4 normalMatrix = place.inverse.transpose;
            Color stored = color.linear;
            for (int i = 0; i < profile.Length; i++)
            {
                Vector2 along = profile[Mathf.Min(i + 1, profile.Length - 1)] - profile[Mathf.Max(i - 1, 0)];
                Vector2 outward = new Vector2(along.y, -along.x).normalized;
                if (i == 0 && profile[i].x == 0) outward = Vector2.down;
                if (i == profile.Length - 1 && profile[i].x == 0) outward = Vector2.up;
                for (int j = 0; j <= segments; j++)
                {
                    float angle = j * sweep / segments * Mathf.Deg2Rad;
                    float x = Mathf.Cos(angle), z = Mathf.Sin(angle);
                    vertices.Add(place.MultiplyPoint3x4(new Vector3(x * profile[i].x, profile[i].y, z * profile[i].x)));
                    normals.Add(normalMatrix.MultiplyVector(new Vector3(x * outward.x, outward.y, z * outward.x)).normalized);
                    colors.Add(stored);
                }
            }
            for (int i = 0; i < profile.Length - 1; i++)
            for (int j = 0; j < segments; j++)
            {
                int a = start + i * row + j, b = a + row;
                if (profile[i].x > 0) triangles.AddRange(new[] { a, b, a + 1 });
                if (profile[i + 1].x > 0) triangles.AddRange(new[] { a + 1, b, b + 1 });
            }
            return this;
        }

        /// <summary>
        /// A flat piece with the given outline, such as a blade or a wing. Every point of the outline must be visible from its middle.
        /// Lies in the x-y plane before it is placed.
        /// </summary>
        public MeshSculptor Plate(Vector2[] outline, float thickness, Matrix4x4 place, Color color)
        {
            Vector2 middle = Vector2.zero;
            foreach (Vector2 point in outline) middle += point / outline.Length;
            Matrix4x4 normalMatrix = place.inverse.transpose;
            int start = vertices.Count, count = outline.Length;

            void Add(Vector2 point, float z, Vector3 normal)
            {
                vertices.Add(place.MultiplyPoint3x4(new Vector3(point.x, point.y, z)));
                normals.Add(normalMatrix.MultiplyVector(normal).normalized);
                colors.Add(color.linear);
            }

            // Both faces share their rims with the edge, so that the outline has no gaps.
            foreach (float side in new[] { 1f, -1f })
            {
                Add(middle, side * thickness, new Vector3(0, 0, side));
                foreach (Vector2 point in outline)
                {
                    Vector2 outwards = (point - middle).normalized;
                    Add(point, side * thickness * 0.5f, new Vector3(outwards.x, outwards.y, side));
                }
            }
            int back = start + count + 1;
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                Face(start, start + 1 + i, start + 1 + next);
                Face(back, back + 1 + i, back + 1 + next);
                Face(start + 1 + i, back + 1 + i, start + 1 + next);
                Face(start + 1 + next, back + 1 + i, back + 1 + next);
            }
            return this;
        }

        /// <summary>A box with bevelled edges and its own colour on top.</summary>
        public MeshSculptor Block(Vector3 center, Vector3 size, float yaw, float bevel, Color color, Color top)
        {
            int start = vertices.Count;
            Quaternion turn = Quaternion.Euler(0, yaw, 0);
            // Four corners for each of the six sides: the side's axis, its sign, and the signs along the two other axes.
            int Corner(int axis, int sign, int u, int v) => start + axis * 8 + (sign > 0 ? 4 : 0) + (u > 0 ? 2 : 0) + (v > 0 ? 1 : 0);
            int[] signs = { -1, 1 };
            for (int axis = 0; axis < 3; axis++)
                foreach (int sign in signs)
                foreach (int u in signs)
                foreach (int v in signs)
                {
                    Vector3 corner = size / 2, normal = Vector3.zero;
                    corner[axis] *= sign;
                    corner[(axis + 1) % 3] = (corner[(axis + 1) % 3] - bevel) * u;
                    corner[(axis + 2) % 3] = (corner[(axis + 2) % 3] - bevel) * v;
                    normal[axis] = sign;
                    vertices.Add(center + turn * corner);
                    normals.Add(turn * normal);
                    colors.Add((axis == 1 && sign > 0 ? top : color).linear);
                }
            for (int axis = 0; axis < 3; axis++)
                foreach (int sign in signs)
                {
                    Face(Corner(axis, sign, -1, -1), Corner(axis, sign, 1, -1), Corner(axis, sign, 1, 1));
                    Face(Corner(axis, sign, -1, -1), Corner(axis, sign, 1, 1), Corner(axis, sign, -1, 1));
                    // The edge between this side and the side of the next axis.
                    foreach (int other in signs)
                    {
                        int next = (axis + 1) % 3, a = Corner(axis, sign, other, -1), b = Corner(axis, sign, other, 1), c = Corner(next, other, -1, sign), d = Corner(next, other, 1, sign);
                        Face(a, b, d);
                        Face(a, d, c);
                    }
                }
            foreach (int x in signs)
            foreach (int y in signs)
            foreach (int z in signs) Face(Corner(0, x, y, z), Corner(1, y, z, x), Corner(2, z, x, y));
            return this;
        }

        /// <summary>A square leaf that looks up before it is turned.</summary>
        public MeshSculptor Leaf(Vector3 center, Quaternion turn, float size, Color color)
        {
            int start = vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                vertices.Add(center + turn * new Vector3(i % 2 == 0 ? -size : size, 0, i < 2 ? -size : size));
                normals.Add(turn * Vector3.up);
                colors.Add(color.linear);
            }
            Face(start, start + 1, start + 2);
            Face(start + 1, start + 2, start + 3);
            return this;
        }

        /// <summary>Adds a triangle that is visible from the side its normals point to.</summary>
        private void Face(int a, int b, int c)
        {
            Vector3 front = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            bool turned = Vector3.Dot(front, normals[a] + normals[b] + normals[c]) < 0;
            triangles.AddRange(turned ? new[] { a, c, b } : new[] { a, b, c });
        }

        /// <summary>A bent stick through several points.</summary>
        public MeshSculptor Bend(float startRadius, float endRadius, Color color, params Vector3[] points)
        {
            for (int i = 0; i < points.Length - 1; i++)
                Stick(points[i], points[i + 1], Mathf.Lerp(startRadius, endRadius, i / (points.Length - 1f)),
                    Mathf.Lerp(startRadius, endRadius, (i + 1) / (points.Length - 1f)), color, 7);
            return this;
        }

        /// <summary>Replaces the content of a mesh.</summary>
        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            // Room for the flapping wings, which move in the shader.
            Bounds bounds = mesh.bounds;
            bounds.Expand(0.4f);
            mesh.bounds = bounds;
        }
    }
}
