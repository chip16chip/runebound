using System.Collections.Generic;
using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// The courtyard itself, modelled on the school yard photo: sand-coloured concrete slabs with dark joints,
    /// a low mint railing round the yard, palms along the front and sides, round shade trees in the corners,
    /// planters and lamp posts behind the stage. Trees, railing and planters are merged into a few meshes (one
    /// per colour) so the phone draws them in a handful of calls.
    /// </summary>
    public sealed partial class ArenaDecor
    {
        static readonly Dictionary<PrimitiveType, Mesh> primitives = new Dictionary<PrimitiveType, Mesh>();
        readonly Dictionary<Material, List<CombineInstance>> batch = new Dictionary<Material, List<CombineInstance>>();

        /// <summary>Colour of the courtyard texture at board point (x, z). Paving first, then the gameplay guides on top.</summary>
        static Color PavingAt(float x, float z, float gateZ, float farZ)
        {
            const float slab = 0.03f, joint = 0.0019f;
            var plaza = z < gateZ;
            int tx = Mathf.FloorToInt((x + 0.3f) / slab), tz = Mathf.FloorToInt((z + 0.45f) / slab);
            var tone = 1f + (Hash(tx, tz) - 0.5f) * 0.1f + (Hash(Mathf.FloorToInt(x * 4000), Mathf.FloorToInt(z * 4000)) - 0.5f) * 0.05f;
            Color c = Hex("#bcab8b") * tone;
            if (plaza) c *= 0.9f;
            if (Mathf.Repeat(x + 0.3f, slab) < joint || Mathf.Repeat(z + 0.45f, slab) < joint) c = Hex("#857862");
            c.a = 1;

            if (!plaza)
            {
                var t = Mathf.Clamp01((z - gateZ) / (farZ - gateZ));
                var half = Mathf.Lerp(0.11f, 0.07f, t);
                if (Mathf.Abs(x) < half) c = Blend(c, Hex("#e2d6ba"), 0.35f); // lighter paved walkway the monsters follow
                if (Mathf.Abs(Mathf.Abs(x) - half) < 0.0022f && Mathf.Repeat(z, 0.03f) < 0.015f) c = Blend(c, Hex("#2f8f88"), 0.7f);
                var r = Mathf.Sqrt(x * x + (z - gateZ) * (z - gateZ));
                for (var k = 1; k <= 3; k++)
                    if (Mathf.Abs(r - k * 0.075f) < 0.0022f) c = Blend(c, Hex("#2f8f88"), 0.55f - k * 0.12f);
            }
            if (Mathf.Abs(z - (gateZ + 0.004f)) < 0.003f) c = Blend(c, Hex("#1f9f97"), 0.95f);
            return c;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                var h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        void BuildRailing()
        {
            // Low mint railing on the curb, open in the middle of the far end (spawn) and near end (gate).
            const float x = 0.32f, zEnd = 0.46f;
            var rail = Solid("#62b8aa");
            var y0 = BoardTop + 0.005f;
            void Run(Vector3 a, Vector3 b)
            {
                var mid = (a + b) / 2; var len = Vector3.Distance(a, b);
                var rot = Quaternion.LookRotation(b - a);
                Part(PrimitiveType.Cube, rail, mid + Vector3.up * (y0 + 0.004f), rot, new Vector3(0.0012f, 0.0012f, len));
                Part(PrimitiveType.Cube, rail, mid + Vector3.up * (y0 + 0.012f), rot, new Vector3(0.002f, 0.0016f, len + 0.002f));
                var posts = Mathf.Max(1, Mathf.RoundToInt(len / 0.045f));
                for (var i = 0; i <= posts; i++)
                    Part(PrimitiveType.Cube, rail, Vector3.Lerp(a, b, i / (float)posts) + Vector3.up * (y0 + 0.006f), rot, new Vector3(0.0016f, 0.012f, 0.0016f));
            }
            Run(new Vector3(-x, 0, -zEnd), new Vector3(-x, 0, zEnd));
            Run(new Vector3(x, 0, -zEnd), new Vector3(x, 0, zEnd));
            Run(new Vector3(-x, 0, zEnd), new Vector3(-0.08f, 0, zEnd));
            Run(new Vector3(0.08f, 0, zEnd), new Vector3(x, 0, zEnd));
            Run(new Vector3(-x, 0, -zEnd), new Vector3(-0.17f, 0, -zEnd));
            Run(new Vector3(0.17f, 0, -zEnd), new Vector3(x, 0, -zEnd));
            Flush("Railing");
        }

        void BuildGreenery()
        {
            var rng = new System.Random(11);
            // Palms along the front edge (as in the photo) and between the yard and the side buildings.
            foreach (var (x, z, h) in new[] {
                (-0.2f, -0.5f, 0.12f), (0.2f, -0.5f, 0.12f), (-0.285f, -0.51f, 0.1f), (0.285f, -0.51f, 0.1f),
                (-0.338f, -0.29f, 0.09f), (0.338f, -0.29f, 0.09f), (-0.338f, 0.0f, 0.085f), (0.338f, 0.02f, 0.085f) })
                Palm(new Vector3(x, GroundTop, z), h, rng);
            // Round shade trees in the corners.
            foreach (var (x, z, h) in new[] { (-0.56f, -0.56f, 0.16f), (0.57f, -0.56f, 0.15f), (-0.315f, 0.495f, 0.12f), (0.315f, 0.5f, 0.12f) })
                ShadeTree(new Vector3(x, GroundTop, z), h, rng);
            // Planters with shrubs and white flowers behind the stage, and two lamp posts.
            foreach (var side in new[] { -1f, 1f })
            {
                var cx = side * 0.215f;
                Part(PrimitiveType.Cube, Solid("#b9b2a6"), new Vector3(cx, GroundTop + 0.004f, -0.555f), Quaternion.identity, new Vector3(0.17f, 0.008f, 0.03f));
                for (var i = 0; i < 7; i++)
                {
                    var p = new Vector3(cx - 0.075f + i * 0.025f, GroundTop + 0.011f, -0.555f + ((float)rng.NextDouble() - 0.5f) * 0.008f);
                    Part(PrimitiveType.Sphere, Solid(i % 2 == 0 ? "#4f9a48" : "#5fae5a"), p, Quaternion.identity, new Vector3(0.022f, 0.014f, 0.022f));
                    if (rng.NextDouble() < 0.6) Part(PrimitiveType.Sphere, Solid("#f4f1e6"), p + new Vector3(0.004f, 0.006f, -0.004f), Quaternion.identity, Vector3.one * 0.004f);
                }
                var lamp = new Vector3(side * 0.13f, GroundTop, -0.535f);
                Part(PrimitiveType.Cylinder, Solid("#e8ecf0"), lamp + Vector3.up * 0.032f, Quaternion.identity, new Vector3(0.0035f, 0.032f, 0.0035f));
                Part(PrimitiveType.Cube, Solid("#e8ecf0"), lamp + Vector3.up * 0.064f, Quaternion.identity, new Vector3(0.018f, 0.0015f, 0.0015f));
                foreach (var dx in new[] { -0.009f, 0.009f })
                    Part(PrimitiveType.Sphere, Solid("#fff3c8"), lamp + new Vector3(dx, 0.069f, 0), Quaternion.identity, Vector3.one * 0.008f);
            }
            Flush("Greenery");
        }

        void Palm(Vector3 basePoint, float h, System.Random rng)
        {
            var lean = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 14f, 0, ((float)rng.NextDouble() - 0.5f) * 14f);
            // Trunk in three slightly narrowing pieces so it reads as a palm, not a pole.
            for (var i = 0; i < 3; i++)
            {
                var seg = h / 3;
                var centre = basePoint + lean * (Vector3.up * (seg * i + seg / 2));
                var w = 0.0085f - i * 0.0012f;
                Part(PrimitiveType.Cylinder, Solid(i % 2 == 0 ? "#8a6a4a" : "#9b7a57"), centre, lean, new Vector3(w, seg / 2, w));
            }
            var top = basePoint + lean * (Vector3.up * h);
            var yaw0 = (float)rng.NextDouble() * 360f;
            for (var i = 0; i < 8; i++)
            {
                var yaw = yaw0 + i * 45f + ((float)rng.NextDouble() - 0.5f) * 12f;
                var len = 0.04f + (float)rng.NextDouble() * 0.012f;
                var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(22f + (float)rng.NextDouble() * 18f, 0, 0);
                Part(PrimitiveType.Cube, Solid(i % 2 == 0 ? "#3f8f4a" : "#5aa85a"), top + rot * new Vector3(0, 0, len / 2), rot, new Vector3(0.009f, 0.0012f, len));
            }
            for (var i = 0; i < 4; i++)
            {
                var rot = Quaternion.Euler(0, yaw0 + 22f + i * 90f, 0) * Quaternion.Euler(-25f, 0, 0);
                Part(PrimitiveType.Cube, Solid("#6dbb63"), top + rot * new Vector3(0, 0, 0.012f), rot, new Vector3(0.006f, 0.0012f, 0.024f));
            }
            for (var i = 0; i < 3; i++)
                Part(PrimitiveType.Sphere, Solid("#6b5a2e"), top + Quaternion.Euler(0, i * 120f, 0) * new Vector3(0.004f, -0.004f, 0), Quaternion.identity, Vector3.one * 0.005f);
        }

        void ShadeTree(Vector3 basePoint, float h, System.Random rng)
        {
            Part(PrimitiveType.Cylinder, Solid("#6e5338"), basePoint + Vector3.up * (h * 0.25f), Quaternion.identity, new Vector3(0.01f, h * 0.25f, 0.01f));
            var crown = basePoint + Vector3.up * (h * 0.62f);
            var size = h * 0.55f;
            Part(PrimitiveType.Sphere, Solid("#3d7f3f"), crown, Quaternion.identity, new Vector3(size * 1.15f, size * 0.85f, size * 1.15f));
            for (var i = 0; i < 4; i++)
            {
                var offset = Quaternion.Euler(0, i * 90f + (float)rng.NextDouble() * 40f, 0) * new Vector3(size * 0.38f, size * 0.18f, 0);
                Part(PrimitiveType.Sphere, Solid(i % 2 == 0 ? "#4f9a48" : "#468c41"), crown + offset, Quaternion.identity, Vector3.one * size * 0.7f);
            }
            Part(PrimitiveType.Sphere, Solid("#5fae5a"), crown + Vector3.up * size * 0.35f, Quaternion.identity, Vector3.one * size * 0.62f);
        }

        // ---------- merged meshes ----------

        void Part(PrimitiveType type, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (!batch.TryGetValue(material, out var list)) batch[material] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = PrimitiveMesh(type), transform = Matrix4x4.TRS(position, rotation, scale) });
        }

        /// <summary>Merges everything queued with Part into one mesh per material under the decor root.</summary>
        void Flush(string name)
        {
            foreach (var pair in batch)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                owned.Add(mesh);
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            batch.Clear();
        }

        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            if (primitives.TryGetValue(type, out var mesh) && mesh != null) return mesh;
            var go = GameObject.CreatePrimitive(type);
            go.SetActive(false);
            mesh = go.GetComponent<MeshFilter>().sharedMesh; // built-in mesh: survives destroying the temporary object
            Object.Destroy(go);
            primitives[type] = mesh;
            return mesh;
        }
    }
}
