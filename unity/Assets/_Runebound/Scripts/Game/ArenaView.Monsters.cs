using System.Collections.Generic;
using Runebound.Gameplay;
using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// Per-kind monster looks, as a data table (display only). Each kind is a body plus ears, horns, hats, a face and so
    /// on, in body-radius units (body centre at the origin, face toward -z, up +y). The pieces of one kind are merged once
    /// into a single mesh with one submesh per colour and shared by every monster of that kind.
    /// The arena material is URP Unlit, so pieces are told apart by tone, not by light: "" is the kind colour,
    /// "+" a lighter and "-" a darker tone of it.
    /// </summary>
    public sealed partial class ArenaView
    {
        enum Shape { Sphere, Ball, Cone, Cube, Cylinder }

        struct Piece { public Shape Shape; public string Color; public Vector3 Position, Size, Euler; }

        sealed class Look { public Piece[] Pieces; public float Top; }

        const string Body = "", Light = "+", Shade = "-", Dark = "#1d2744", White = "#fff7ee", Gold = "#ffd23f";

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Piece P(Shape shape, string color, Vector3 position, Vector3 size, Vector3 euler = default)
            => new Piece { Shape = shape, Color = color, Position = position, Size = size, Euler = euler };

        /// <summary>Two big eyes with a white glint, and a small smile made of two strokes.</summary>
        static IEnumerable<Piece> Face(float y, float z, float spread, float s = 1, float mouthDrop = 0.3f)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                yield return P(Shape.Ball, Dark, V(side * spread, y, z), V(0.26f, 0.34f, 0.16f) * s);
                yield return P(Shape.Ball, White, V(side * spread + 0.05f * s, y + 0.08f * s, z - 0.07f * s), V(0.1f, 0.1f, 0.06f) * s);
                yield return P(Shape.Ball, Dark, V(side * 0.075f * s, y - mouthDrop * s, z - 0.02f), V(0.21f, 0.075f, 0.08f) * s, V(0, 0, side * 25)); // seen from the front: outer ends up
            }
        }

        /// <summary>Lighter patch high on the front-left of the body: reads as a light source on an unlit material.</summary>
        static Piece Gloss(float y, float z) => P(Shape.Ball, Light, V(-0.4f, y, z), V(0.42f, 0.28f, 0.12f), V(0, 0, 25));

        /// <summary>Pieces spread evenly around an axis: crown points and tentacles on a ring around y, or star rays in the face plane.</summary>
        static IEnumerable<Piece> Around(int count, Shape shape, string color, Vector3 centre, float radius, Vector3 size, bool flat)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = i * 360f / count;
                if (flat) // in the face plane (x/y), pointing outward like star rays
                {
                    var rotation = Quaternion.Euler(0, 0, angle);
                    yield return P(shape, color, centre + rotation * V(0, radius, 0), size, V(0, 0, angle));
                }
                else // standing up on a ring around y, like crown points
                {
                    var rad = angle * Mathf.Deg2Rad;
                    yield return P(shape, color, centre + V(Mathf.Sin(rad) * radius, 0, -Mathf.Cos(rad) * radius), size);
                }
            }
        }

        static Look L(float top, params object[] parts)
        {
            var pieces = new List<Piece>();
            foreach (var part in parts)
                if (part is Piece piece) pieces.Add(piece);
                else pieces.AddRange((IEnumerable<Piece>)part);
            return new Look { Pieces = pieces.ToArray(), Top = top };
        }

        /// <summary>One entry per GameRules.Monsters tier, in the same order as the HTML reference.</summary>
        static readonly Look[] Looks =
        {
            // 0 Bé Bông: soft squashed puff with a tuft and pink cheeks
            L(1.05f,
                P(Shape.Sphere, Body, V(0, 0, 0), V(2.1f, 1.7f, 2f)),
                P(Shape.Ball, Light, V(0, 0.85f, 0.05f), V(0.4f, 0.35f, 0.4f)),
                P(Shape.Ball, Light, V(-0.2f, 0.78f, 0.1f), V(0.32f, 0.28f, 0.32f)),
                P(Shape.Ball, Light, V(0.2f, 0.78f, 0.1f), V(0.32f, 0.28f, 0.32f)),
                P(Shape.Ball, "#ff8fc0", V(-0.58f, -0.12f, -0.74f), V(0.3f, 0.17f, 0.1f)),
                P(Shape.Ball, "#ff8fc0", V(0.58f, -0.12f, -0.74f), V(0.3f, 0.17f, 0.1f)),
                Gloss(0.4f, -0.72f),
                Face(0.1f, -0.88f, 0.32f)),

            // 1 Mầm Mây: sprout with two leaves riding a little cloud
            L(1.75f,
                P(Shape.Sphere, Body, V(0, 0.05f, 0), V(2f, 1.85f, 2f)),
                P(Shape.Ball, White, V(-0.72f, -0.62f, -0.15f), V(0.8f, 0.6f, 0.8f)),
                P(Shape.Ball, White, V(0.72f, -0.62f, -0.15f), V(0.8f, 0.6f, 0.8f)),
                P(Shape.Ball, White, V(0, -0.8f, -0.35f), V(0.9f, 0.5f, 0.7f)),
                P(Shape.Cylinder, "#3f9e6c", V(0, 1.05f, 0), V(0.1f, 0.18f, 0.1f)),
                P(Shape.Ball, "#4fbf86", V(-0.36f, 1.32f, 0), V(0.75f, 0.36f, 0.18f), V(0, 0, 30)),
                P(Shape.Ball, "#4fbf86", V(0.38f, 1.38f, 0), V(0.8f, 0.38f, 0.18f), V(0, 0, -35)),
                Gloss(0.5f, -0.72f),
                Face(0.15f, -0.88f, 0.3f)),

            // 2 Bí Ngô: ribbed pumpkin with a stem and a leaf
            L(1.25f,
                P(Shape.Sphere, Shade, V(-0.55f, 0, 0.05f), V(1.3f, 1.6f, 1.7f)),
                P(Shape.Sphere, Shade, V(0.55f, 0, 0.05f), V(1.3f, 1.6f, 1.7f)),
                P(Shape.Sphere, Body, V(0, 0, 0), V(1.5f, 1.7f, 1.95f)),
                P(Shape.Cylinder, "#6b8f3a", V(0.04f, 0.92f, 0), V(0.2f, 0.16f, 0.2f), V(0, 0, -12)),
                P(Shape.Ball, "#7cc46a", V(0.32f, 0.9f, -0.05f), V(0.5f, 0.12f, 0.3f), V(0, 0, -20)),
                Gloss(0.42f, -0.78f),
                Face(0.1f, -0.92f, 0.3f)),

            // 3 Mèo Bóng: round cat, pointed ears with pink insides, whiskers and a tail
            L(1.4f,
                P(Shape.Sphere, Body, V(0, 0, 0), V(2f, 1.85f, 1.9f)),
                P(Shape.Cone, Body, V(-0.5f, 0.6f, 0), V(0.6f, 0.65f, 0.45f), V(0, 0, 22)),
                P(Shape.Cone, Body, V(0.5f, 0.6f, 0), V(0.6f, 0.65f, 0.45f), V(0, 0, -22)),
                P(Shape.Cone, "#f7c2d6", V(-0.5f, 0.64f, -0.14f), V(0.32f, 0.42f, 0.2f), V(0, 0, 22)),
                P(Shape.Cone, "#f7c2d6", V(0.5f, 0.64f, -0.14f), V(0.32f, 0.42f, 0.2f), V(0, 0, -22)),
                P(Shape.Cube, Dark, V(-0.82f, -0.1f, -0.62f), V(0.5f, 0.035f, 0.035f), V(0, 0, -8)),
                P(Shape.Cube, Dark, V(-0.82f, -0.24f, -0.62f), V(0.5f, 0.035f, 0.035f), V(0, 0, 8)),
                P(Shape.Cube, Dark, V(0.82f, -0.1f, -0.62f), V(0.5f, 0.035f, 0.035f), V(0, 0, 8)),
                P(Shape.Cube, Dark, V(0.82f, -0.24f, -0.62f), V(0.5f, 0.035f, 0.035f), V(0, 0, -8)),
                P(Shape.Ball, Shade, V(0.78f, 0.15f, 0.7f), V(0.3f, 1.15f, 0.3f), V(0, 0, -30)),
                Gloss(0.45f, -0.7f),
                Face(0.12f, -0.86f, 0.32f)),

            // 4 Sứa Sao: floating dome with a frilled rim, tentacles and a gold star
            L(1.6f,
                P(Shape.Sphere, Body, V(0, 0.2f, 0), V(2.1f, 1.7f, 2.1f)),
                P(Shape.Ball, Light, V(0, -0.25f, 0), V(2.2f, 0.32f, 2.2f)),
                Around(5, Shape.Ball, Shade, V(0, -0.6f, 0), 0.6f, V(0.2f, 0.8f, 0.2f), false),
                P(Shape.Ball, Gold, V(0, 1.2f, 0), V(0.26f, 0.26f, 0.16f)),
                Around(5, Shape.Cone, Gold, V(0, 1.2f, 0), 0.06f, V(0.16f, 0.26f, 0.1f), true),
                Gloss(0.65f, -0.72f),
                Face(0.28f, -0.96f, 0.32f, 1, 0.28f)),

            // 5 Cáo Lửa: fox with tall dark-tipped ears, white muzzle, a flame tuft and a white-tipped tail
            L(1.6f,
                P(Shape.Sphere, Body, V(0, 0, 0), V(2f, 1.85f, 1.9f)),
                P(Shape.Cone, Body, V(-0.45f, 0.6f, 0), V(0.5f, 0.85f, 0.36f), V(0, 0, 16)),
                P(Shape.Cone, Body, V(0.45f, 0.6f, 0), V(0.5f, 0.85f, 0.36f), V(0, 0, -16)),
                P(Shape.Cone, "#6a2d2d", V(-0.6f, 1.15f, 0), V(0.26f, 0.32f, 0.2f), V(0, 0, 16)),
                P(Shape.Cone, "#6a2d2d", V(0.6f, 1.15f, 0), V(0.26f, 0.32f, 0.2f), V(0, 0, -16)),
                P(Shape.Cone, "#ffcf6b", V(0, 0.82f, 0.05f), V(0.32f, 0.5f, 0.32f)),
                P(Shape.Ball, White, V(0, -0.32f, -0.72f), V(1.05f, 0.75f, 0.6f)),
                P(Shape.Ball, Dark, V(0, -0.14f, -1.02f), V(0.18f, 0.13f, 0.12f)),
                P(Shape.Ball, Body, V(0.8f, 0, 0.7f), V(0.55f, 1.3f, 0.55f), V(0, 0, -40)),
                P(Shape.Ball, White, V(1.18f, 0.46f, 0.7f), V(0.42f, 0.5f, 0.42f), V(0, 0, -40)),
                Gloss(0.48f, -0.7f),
                Face(0.2f, -0.84f, 0.32f, 1, 0.52f)),

            // 6 Tinh Linh: tall glowing spirit with wispy tails, a little light on top and two floating orbs
            L(1.8f,
                P(Shape.Sphere, Body, V(0, 0.15f, 0), V(1.8f, 2.2f, 1.8f)),
                P(Shape.Cone, Body, V(-0.42f, -0.5f, 0), V(0.42f, 0.5f, 0.42f), V(180, 0, 0)),
                P(Shape.Cone, Body, V(0, -0.55f, 0), V(0.46f, 0.5f, 0.46f), V(180, 0, 0)),
                P(Shape.Cone, Body, V(0.42f, -0.5f, 0), V(0.42f, 0.5f, 0.42f), V(180, 0, 0)),
                P(Shape.Cylinder, Light, V(0, 1.32f, 0), V(0.06f, 0.1f, 0.06f)),
                P(Shape.Ball, "#ffe9a8", V(0, 1.5f, 0), V(0.26f, 0.26f, 0.26f)),
                P(Shape.Ball, "#e9e2ff", V(-1.1f, 0.55f, 0), V(0.3f, 0.3f, 0.3f)),
                P(Shape.Ball, "#e9e2ff", V(1.1f, 0.3f, 0.1f), V(0.24f, 0.24f, 0.24f)),
                Gloss(0.7f, -0.66f),
                Face(0.35f, -0.82f, 0.28f)),

            // 7 Nấm Khổng Lồ: big spotted cap on a pale stem, face on the stem
            L(1.45f,
                P(Shape.Cylinder, "#fff0d6", V(0, -0.45f, 0), V(1.25f, 0.55f, 1.2f)),
                P(Shape.Sphere, "#f4dfba", V(0, 0.2f, 0), V(2.2f, 0.4f, 2.2f)),
                P(Shape.Sphere, Body, V(0, 0.5f, 0), V(2.5f, 1.45f, 2.5f)),
                P(Shape.Ball, White, V(-0.6f, 0.9f, -0.62f), V(0.42f, 0.3f, 0.2f), V(-30, 0, 20)),
                P(Shape.Ball, White, V(0.55f, 1.0f, -0.5f), V(0.36f, 0.26f, 0.2f), V(-30, 0, -20)),
                P(Shape.Ball, White, V(0.05f, 1.2f, 0.05f), V(0.4f, 0.16f, 0.4f)),
                P(Shape.Ball, White, V(-0.95f, 0.7f, 0.3f), V(0.2f, 0.3f, 0.3f), V(0, 0, 50)),
                P(Shape.Ball, White, V(0.9f, 0.75f, 0.45f), V(0.2f, 0.3f, 0.3f), V(0, 0, -50)),
                Face(-0.42f, -0.62f, 0.24f, 0.85f, 0.26f)),

            // 8 Rồng Con: baby dragon with horns, wings, belly plate, back spikes and a tail
            L(1.45f,
                P(Shape.Sphere, Body, V(0, 0, 0), V(2f, 1.9f, 1.9f)),
                P(Shape.Cone, "#fff0d0", V(-0.38f, 0.7f, 0.05f), V(0.3f, 0.55f, 0.3f), V(0, 0, 18)),
                P(Shape.Cone, "#fff0d0", V(0.38f, 0.7f, 0.05f), V(0.3f, 0.55f, 0.3f), V(0, 0, -18)),
                P(Shape.Ball, Shade, V(-0.98f, 0.3f, 0.35f), V(0.12f, 0.95f, 0.75f), V(0, 0, 35)),
                P(Shape.Ball, Shade, V(0.98f, 0.3f, 0.35f), V(0.12f, 0.95f, 0.75f), V(0, 0, -35)),
                P(Shape.Ball, "#ffd9c2", V(0, -0.38f, -0.68f), V(1.15f, 1.05f, 0.5f)),
                P(Shape.Cone, Shade, V(0, 0.72f, 0.45f), V(0.24f, 0.3f, 0.24f), V(30, 0, 0)),
                P(Shape.Cone, Shade, V(0, 0.42f, 0.8f), V(0.24f, 0.3f, 0.24f), V(60, 0, 0)),
                P(Shape.Cone, Shade, V(0, 0.02f, 0.94f), V(0.24f, 0.3f, 0.24f), V(88, 0, 0)),
                P(Shape.Cone, Body, V(0, -0.5f, 0.8f), V(0.5f, 0.9f, 0.5f), V(110, 0, 0)),
                Gloss(0.48f, -0.7f),
                Face(0.2f, -0.84f, 0.32f, 1, 0.28f)),

            // 9 Vua Kẹo: candy king with pink stripes, a gold crown with a gem and a lollipop sceptre
            L(1.65f,
                P(Shape.Sphere, Body, V(0, 0, 0), V(2.1f, 2f, 2f)),
                P(Shape.Ball, "#ff7aa8", V(0, 0.38f, 0), V(2.08f, 0.24f, 1.96f)),
                P(Shape.Ball, "#ff7aa8", V(0, -0.4f, 0), V(2.06f, 0.24f, 1.94f)),
                P(Shape.Cylinder, Gold, V(0, 0.98f, 0), V(1f, 0.1f, 1f)),
                Around(5, Shape.Cone, Gold, V(0, 1.06f, 0), 0.42f, V(0.24f, 0.38f, 0.24f), false),
                P(Shape.Ball, "#ff4d6d", V(0, 0.98f, -0.5f), V(0.18f, 0.16f, 0.1f)),
                P(Shape.Cylinder, White, V(1.1f, -0.05f, -0.25f), V(0.08f, 0.55f, 0.08f)),
                P(Shape.Ball, "#ff7aa8", V(1.1f, 0.6f, -0.25f), V(0.5f, 0.5f, 0.2f)),
                P(Shape.Ball, White, V(1.1f, 0.6f, -0.37f), V(0.22f, 0.22f, 0.06f)),
                Gloss(0.6f, -0.72f),
                Face(0.06f, -0.9f, 0.32f)),
        };

        /// <summary>
        /// Boss crown, added to the body mesh of a boss (Vua Kẹo already wears one). Sits on the head between ears and
        /// horns, so it hops and rocks with the body and flashes with it.
        /// </summary>
        static IEnumerable<Piece> BossCrown(float head)
        {
            var y = head + 0.03f; // band sits just on the top of the head
            yield return P(Shape.Cylinder, Gold, V(0, y, 0.02f), V(0.9f, 0.09f, 0.9f));
            foreach (var point in Around(5, Shape.Cone, Gold, V(0, y + 0.07f, 0.02f), 0.38f, V(0.22f, 0.34f, 0.22f), false)) yield return point;
            yield return P(Shape.Ball, "#ff4d6d", V(0, y, -0.44f), V(0.17f, 0.15f, 0.1f));
            yield return P(Shape.Ball, "#7de3ff", V(-0.3f, y, -0.33f), V(0.1f, 0.1f, 0.08f));
            yield return P(Shape.Ball, "#7de3ff", V(0.3f, y, -0.33f), V(0.1f, 0.1f, 0.08f));
        }

        /// <summary>Top of the head: the highest of the big round pieces (body, cap, dome).</summary>
        static float HeadTop(int tier)
        {
            var top = 0f;
            foreach (var piece in Looks[tier].Pieces)
                if (piece.Shape == Shape.Sphere) top = Mathf.Max(top, piece.Position.y + piece.Size.y * 0.5f);
            return top;
        }

        /// <summary>Height of the HP bar line in body radii: above ears and hats, and above a boss crown.</summary>
        static float BarTop(int tier, bool boss) => boss && !WearsOwnCrown(tier) ? Mathf.Max(Looks[tier].Top, HeadTop(tier) + 0.5f) : Looks[tier].Top;

        static bool WearsOwnCrown(int tier) => tier == GameRules.Monsters.Length - 1; // Vua Kẹo

        static readonly Dictionary<int, Mesh> lookMeshes = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, string[]> lookColors = new Dictionary<int, string[]>();
        static Mesh[] shapes;

        /// <summary>Merged mesh of one kind (boss or not), built on first use and shared by every monster of that kind.</summary>
        static Mesh LookMesh(int tier, bool boss, out string[] colors)
        {
            var key = tier + (boss ? 100 : 0);
            if (lookMeshes.TryGetValue(key, out var cached) && cached != null) { colors = lookColors[key]; return cached; }
            shapes = shapes ?? new[] { Ball(24, 16), Ball(10, 7), Cone(12), Cube(), Cylinder(12) };
            var kindColor = GameRules.Monsters[tier].Color;
            var order = new List<string>();
            var groups = new Dictionary<string, List<Piece>>();
            var pieces = new List<Piece>(Looks[tier].Pieces);
            if (boss && !WearsOwnCrown(tier)) pieces.AddRange(BossCrown(HeadTop(tier)));
            foreach (var piece in pieces)
            {
                var hex = Resolve(piece.Color, kindColor);
                if (!groups.TryGetValue(hex, out var list)) { groups[hex] = list = new List<Piece>(); order.Add(hex); }
                list.Add(piece);
            }
            var vertices = new List<Vector3>();
            var mesh = new Mesh { name = (boss ? "Boss " : "Monster ") + GameRules.Monsters[tier].Name, subMeshCount = order.Count };
            var triangles = new List<int>[order.Count];
            for (var g = 0; g < order.Count; g++)
            {
                triangles[g] = new List<int>();
                foreach (var piece in groups[order[g]])
                {
                    var source = shapes[(int)piece.Shape];
                    var matrix = Matrix4x4.TRS(piece.Position, Quaternion.Euler(piece.Euler), piece.Size);
                    var offset = vertices.Count;
                    foreach (var v in source.vertices) vertices.Add(matrix.MultiplyPoint3x4(v));
                    foreach (var t in source.triangles) triangles[g].Add(offset + t);
                }
            }
            mesh.SetVertices(vertices);
            for (var g = 0; g < order.Count; g++) mesh.SetTriangles(triangles[g], g);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true); // GPU only from here: no CPU copy kept on the phone
            lookMeshes[key] = mesh;
            lookColors[key] = colors = order.ToArray();
            return mesh;
        }

        static string Resolve(string color, string kindColor)
        {
            if (color != Light && color != Shade && color != Body) return color;
            ColorUtility.TryParseHtmlString(kindColor, out var c);
            if (color == Light) c = Color.Lerp(c, Color.white, 0.45f);
            if (color == Shade) c = Color.Lerp(c, Color.black, 0.22f);
            return "#" + ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();
        }

        /// <summary>Builds the shape of one monster (no HP bar). Used by the arena and by the editor lineup capture.</summary>
        Transform BuildMonsterBody(int tier, bool boss, Transform parent, out MeshRenderer renderer)
        {
            var mesh = LookMesh(tier, boss, out var colors);
            var go = new GameObject("Body", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[colors.Length];
            for (var i = 0; i < colors.Length; i++) materials[i] = Mat(colors[i]);
            renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return go.transform;
        }

        /// <summary>Editor/test check: one look per monster kind, each builds a non-empty mesh that fits its HP bar.</summary>
        public static string CheckMonsterLooks()
        {
            if (Looks.Length != GameRules.Monsters.Length) return $"{Looks.Length} looks for {GameRules.Monsters.Length} monster kinds";
            for (var tier = 0; tier < Looks.Length; tier++)
                foreach (var boss in new[] { false, true })
                {
                    lookMeshes.Remove(tier + (boss ? 100 : 0));
                    var mesh = LookMesh(tier, boss, out var colors);
                    var name = (boss ? "boss " : "") + "tier " + tier;
                    if (mesh.vertexCount == 0 || mesh.subMeshCount != colors.Length) return $"{name}: empty or mismatched mesh";
                    if (mesh.bounds.max.y > BarTop(tier, boss) + 0.05f) return $"{name}: top {mesh.bounds.max.y:F2} above bar line {BarTop(tier, boss)}";
                    if (mesh.bounds.min.y < -1.1f) return $"{name}: sinks {mesh.bounds.min.y:F2} below the ground";
                }
            return null;
        }

        // ---------- source shapes: unit size, built in code so they are readable and need no temporary GameObjects ----------

        /// <summary>UV sphere of diameter 1.</summary>
        static Mesh Ball(int segments, int rings)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i <= rings; i++)
            {
                var theta = Mathf.PI * i / rings;
                for (var j = 0; j <= segments; j++)
                {
                    var phi = 2 * Mathf.PI * j / segments;
                    vertices.Add(0.5f * new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi)));
                }
            }
            for (var i = 0; i < rings; i++)
                for (var j = 0; j < segments; j++)
                {
                    int a = i * (segments + 1) + j, b = a + 1, c = a + segments + 1, d = c + 1;
                    triangles.AddRange(new[] { a, b, d, a, d, c });
                }
            return Build("Ball", vertices, triangles);
        }

        /// <summary>Cone of base diameter 1 and height 1, pivot at the centre of its base, tip toward +y.</summary>
        static Mesh Cone(int segments)
        {
            var vertices = new List<Vector3> { V(0, 1, 0), V(0, 0, 0) };
            var triangles = new List<int>();
            for (var j = 0; j < segments; j++)
            {
                var phi = 2 * Mathf.PI * j / segments;
                vertices.Add(0.5f * new Vector3(Mathf.Cos(phi), 0, Mathf.Sin(phi)));
            }
            for (var j = 0; j < segments; j++)
            {
                int a = 2 + j, b = 2 + (j + 1) % segments;
                triangles.AddRange(new[] { 0, b, a, 1, a, b });
            }
            return Build("Cone", vertices, triangles);
        }

        /// <summary>Cylinder of diameter 1 and height 2 centred on the origin, like Unity's primitive.</summary>
        static Mesh Cylinder(int segments)
        {
            var vertices = new List<Vector3> { V(0, 1, 0), V(0, -1, 0) };
            var triangles = new List<int>();
            for (var j = 0; j < segments; j++)
            {
                var phi = 2 * Mathf.PI * j / segments;
                var x = 0.5f * Mathf.Cos(phi);
                var z = 0.5f * Mathf.Sin(phi);
                vertices.Add(V(x, 1, z));
                vertices.Add(V(x, -1, z));
            }
            for (var j = 0; j < segments; j++)
            {
                int top = 2 + 2 * j, bottom = top + 1, nextTop = 2 + 2 * ((j + 1) % segments), nextBottom = nextTop + 1;
                triangles.AddRange(new[] { top, nextTop, nextBottom, top, nextBottom, bottom, 0, nextTop, top, 1, bottom, nextBottom });
            }
            return Build("Cylinder", vertices, triangles);
        }

        /// <summary>Unit cube centred on the origin.</summary>
        static Mesh Cube()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var u = Vector3.Cross(n, Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up);
                var v = Vector3.Cross(u, n);
                var o = vertices.Count;
                vertices.Add(0.5f * (n - u - v)); vertices.Add(0.5f * (n - u + v)); vertices.Add(0.5f * (n + u + v)); vertices.Add(0.5f * (n + u - v));
                var outward = Vector3.Dot(Vector3.Cross(vertices[o + 1] - vertices[o], vertices[o + 2] - vertices[o]), n) > 0;
                triangles.AddRange(outward ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 } : new[] { o, o + 2, o + 1, o, o + 3, o + 2 });
            }
            return Build("Cube", vertices, triangles);
        }

        static Mesh Build(string name, List<Vector3> vertices, List<int> triangles)
        {
            var mesh = new Mesh { name = "Monster part " + name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}
