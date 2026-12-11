using System.Collections.Generic;
using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// Display-only dressing for the arena, laid out like the school campus: the courtyard is the board, monsters
    /// come out of the hall (Nhà E) at the far end and the gate stands on the stage at the near end.
    /// Everything is built once in code under the arena (so it follows the AR anchor), has no colliders and reads
    /// nothing but the gate HP it is given. The base material is URP Unlit, so shading is faked with face colours.
    /// </summary>
    public sealed partial class ArenaDecor
    {
        const float BoardTop = 0.0075f;
        const float GroundTop = 0.002f;
        static readonly Color Teal = Hex("#68e1db"), Gold = Hex("#ffd68a"), Red = Hex("#ff6b6b"), Purple = Hex("#b48cff");

        readonly Material baseMaterial;
        readonly List<Object> owned = new List<Object>();
        readonly Dictionary<string, Material> solid = new Dictionary<string, Material>();
        readonly Transform root;
        Material archMat, ringMat, spawnMat;
        LineRenderer spawnRing;
        Transform gem;
        float lastHp = 1, flash, spawnPulse, clock;

        struct Building
        {
            public float X, Z, W, H, D; public string Wall; public float Lit; public bool Gable;
            public Building(float x, float z, float w, float h, float d, string wall, float lit = 0.45f, bool gable = false)
            { X = x; Z = z; W = w; H = h; D = d; Wall = wall; Lit = lit; Gable = gable; }
        }

        // Metres in arena space: +z is the far end (monster spawn), -z the near end (gate, player side).
        static readonly Building[] Campus =
        {
            new Building(0f, 0.56f, 0.42f, 0.13f, 0.14f, "#7a3f4c", 0.6f, true), // Nhà E · hall (spawn)
            new Building(0.02f, 0.76f, 0.18f, 0.34f, 0.12f, "#3c4f74", 0.5f),      // Nhà V
            new Building(-0.34f, 0.59f, 0.18f, 0.15f, 0.14f, "#33496b"),           // Nhà B
            new Building(0.35f, 0.62f, 0.2f, 0.24f, 0.14f, "#33496b"),             // Nhà D
            new Building(-0.44f, 0.2f, 0.17f, 0.29f, 0.36f, "#2c5aa8", 0.4f),      // Nhà H
            new Building(-0.43f, -0.17f, 0.16f, 0.11f, 0.2f, "#2f5e57"),           // Hội trường A7
            new Building(-0.42f, -0.41f, 0.18f, 0.035f, 0.18f, "#3a4a44", 0.2f),   // Nhà A · library (cut low for the camera)
            new Building(0.46f, 0.41f, 0.16f, 0.25f, 0.17f, "#2f5e57", 0.6f),      // KTX Nam
            new Building(0.43f, 0.14f, 0.15f, 0.17f, 0.21f, "#33496b"),            // Nhà F
            new Building(0.43f, -0.12f, 0.14f, 0.11f, 0.15f, "#33496b"),           // Nhà C
            new Building(0.45f, -0.38f, 0.17f, 0.045f, 0.2f, "#2f5e57", 0.3f),     // KTX Nữ (cut low for the camera)
        };

        public ArenaDecor(Transform arena, Material baseMaterial, ArenaView view)
        {
            this.baseMaterial = baseMaterial;
            root = new GameObject("Campus Decor").transform;
            root.SetParent(arena, false);

            var board = arena.Find("ArenaBoard");
            if (board != null && board.TryGetComponent<Renderer>(out var boardRenderer)) boardRenderer.sharedMaterial = Solid("#3b4763");
            var oldGate = arena.Find("Gate");
            if (oldGate != null && oldGate.TryGetComponent<Renderer>(out var gateRenderer)) gateRenderer.enabled = false;

            BuildGround();
            BuildFloor(view);
            BuildBorder();
            var rng = new System.Random(7);
            foreach (var b in Campus) BuildBuilding(b, rng);
            BuildSpawn(view);
            BuildGate(view);
            BuildCrowd();
        }

        /// <summary>
        /// Called every frame by ArenaView. hp is the gate HP in 0..1, spawned is true when a monster appeared,
        /// defeated is how many monsters were beaten this frame, cam faces the speech bubbles.
        /// </summary>
        public void Tick(float dt, float hp, bool spawned, int defeated, Camera cam)
        {
            clock += dt;
            if (hp < lastHp - 0.001f) flash = 0.2f;
            lastHp = hp;
            flash = Mathf.Max(0, flash - dt);
            if (spawned) spawnPulse = 0.5f;
            spawnPulse = Mathf.Max(0, spawnPulse - dt);

            var low = hp < 0.3f;
            var beat = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(clock * 4f));
            var gateColor = flash > 0 ? Color.Lerp(Red, Color.white, 0.5f) : low ? Color.Lerp(Hex("#4a1820"), Red, beat) : Teal;
            archMat.color = gateColor;
            ringMat.color = low || flash > 0 ? gateColor : Teal;
            if (gem != null) gem.localRotation = Quaternion.Euler(0, clock * 90f, 0) * Quaternion.Euler(45, 0, 45);
            spawnMat.color = Color.Lerp(Purple, Color.white, spawnPulse);
            if (spawnRing != null) spawnRing.widthMultiplier = 0.004f + spawnPulse * 0.006f;
            TickCrowd(dt, hp, defeated, cam);
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root.gameObject);
            foreach (var o in owned) if (o != null) Object.Destroy(o);
            owned.Clear(); solid.Clear();
        }

        // ---------- pieces ----------

        void BuildGround()
        {
            // Dark campus ground under the buildings, just below the board top.
            Box("Ground", new Vector3(0, GroundTop - 0.005f, 0.165f), new Vector3(1.22f, 0.01f, 1.38f), Solid("#121c2e"));
        }

        void BuildFloor(ArenaView view)
        {
            const int W = 192, H = 288;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "Courtyard" };
            owned.Add(tex);
            var pixels = new Color32[W * H];
            var gateZ = view.gateZ; var farZ = view.farZ;
            Color teal = Teal, ring = Hex("#60bdde"), ray = Hex("#7bd9f3");
            for (var j = 0; j < H; j++)
                for (var i = 0; i < W; i++)
                {
                    var x = (i + 0.5f) / W * 0.6f - 0.3f;
                    var z = (j + 0.5f) / H * 0.9f - 0.45f;
                    var plaza = z < gateZ;
                    Color c = plaza ? Hex("#1a2335") : Hex("#0f2638");
                    var gx = Mathf.Repeat(x, 0.05f) / 0.05f; var gz = Mathf.Repeat(z, 0.05f) / 0.05f;
                    if (gx < 0.05f || gz < 0.05f) c = Blend(c, Color.white, plaza ? 0.06f : 0.035f);
                    var dx = x; var dz = z - gateZ;
                    var r = Mathf.Sqrt(dx * dx + dz * dz);
                    if (!plaza)
                    {
                        for (var k = 1; k <= 7; k++)
                            if (Mathf.Abs(r - k * 0.075f) < 0.0022f) c = Blend(c, ring, 0.45f - k * 0.05f);
                        var a = Mathf.Atan2(dz, dx);
                        var step = Mathf.PI / 8;
                        var off = Mathf.Abs(Mathf.Repeat(a + step * 0.5f, step) - step * 0.5f) * r;
                        if (off < 0.0012f) c = Blend(c, ray, 0.12f);
                        var t = Mathf.Clamp01((z - gateZ) / (farZ - gateZ));
                        var half = Mathf.Lerp(0.11f, 0.07f, t);
                        if (Mathf.Abs(x) < half) c = Blend(c, teal, 0.1f);
                        if (Mathf.Abs(Mathf.Abs(x) - half) < 0.0022f && Mathf.Repeat(z, 0.03f) < 0.015f) c = Blend(c, teal, 0.4f);
                    }
                    if (Mathf.Abs(z - (gateZ + 0.004f)) < 0.003f) c = Blend(c, teal, 0.95f);
                    pixels[j * W + i] = c;
                }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            var mat = Own(new Material(baseMaterial) { name = "Courtyard", color = Color.white, mainTexture = tex });
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.name = "Courtyard";
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = new Vector3(0, BoardTop + 0.0006f, 0);
            quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
            quad.transform.localScale = new Vector3(0.6f, 0.9f, 1);
            quad.GetComponent<Renderer>().sharedMaterial = mat;
        }

        void BuildBorder()
        {
            var stone = Solid("#56658a");
            const float h = 0.016f, t = 0.016f, y = BoardTop + h * 0.5f - 0.004f;
            Box("Border far", new Vector3(0, y, 0.45f + t * 0.5f), new Vector3(0.6f + 2 * t, h, t), stone);
            Box("Border near", new Vector3(0, y, -0.45f - t * 0.5f), new Vector3(0.6f + 2 * t, h, t), stone);
            Box("Border left", new Vector3(-0.3f - t * 0.5f, y, 0), new Vector3(t, h, 0.9f), stone);
            Box("Border right", new Vector3(0.3f + t * 0.5f, y, 0), new Vector3(t, h, 0.9f), stone);
        }

        void BuildBuilding(Building b, System.Random rng)
        {
            var wall = Hex(b.Wall);
            var tex = WindowTexture(wall, b.Lit, rng);
            var front = Own(new Material(baseMaterial) { name = "Wall front " + b.Wall, color = Color.white, mainTexture = tex });
            var side = Own(new Material(baseMaterial) { name = "Wall side " + b.Wall, color = new Color(0.72f, 0.74f, 0.8f), mainTexture = tex });
            var top = Solid(ToHex(Color.Lerp(wall, Color.white, 0.18f)));
            var go = new GameObject("Building", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(b.X, GroundTop, b.Z);
            var mesh = BoxMesh(b.W, b.H, b.D);
            owned.Add(mesh);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { top, front, side };
            if (b.Gable)
            {
                // A box turned 45° about its long axis; the lower half sits inside the building, leaving a pitched roof.
                var size = b.D * 0.62f;
                Box("Roof", new Vector3(b.X, GroundTop + b.H, b.Z), new Vector3(b.W + 0.02f, size, size), Solid("#a2566a"), Quaternion.Euler(45, 0, 0));
                // Hall doors face the courtyard: the dark opening the monsters come out of.
                Box("Hall door", new Vector3(b.X, GroundTop + 0.03f, b.Z - b.D * 0.5f - 0.001f), new Vector3(0.05f, 0.06f, 0.004f), Solid("#2a1a24"));
            }
        }

        void BuildSpawn(ArenaView view)
        {
            spawnMat = Own(new Material(baseMaterial) { name = "Spawn", color = Purple });
            spawnRing = FloorRing("Spawn ring", new Vector3(0, BoardTop + 0.0015f, view.farZ - 0.03f), 0.045f, 0.045f, 0.004f, spawnMat);
            FloorRing("Spawn ring inner", new Vector3(0, BoardTop + 0.0015f, view.farZ - 0.03f), 0.025f, 0.025f, 0.002f, Solid("#d6c2ff"));
        }

        void BuildGate(ArenaView view)
        {
            var z = view.gateZ - 0.034f;
            var stageTop = BoardTop + 0.012f;
            Box("Stage", new Vector3(0, BoardTop + 0.006f, z), new Vector3(0.3f, 0.012f, 0.07f), Solid("#4a5675"));
            Box("Stage edge", new Vector3(0, stageTop + 0.0005f, z + 0.035f), new Vector3(0.3f, 0.001f, 0.003f), Solid("#8794b2"));
            var pillar = Solid("#7a87a6");
            foreach (var x in new[] { -0.1f, 0.1f })
            {
                Box("Gate pillar", new Vector3(x, stageTop + 0.07f, z), new Vector3(0.025f, 0.14f, 0.025f), pillar);
                Box("Gate cap", new Vector3(x, stageTop + 0.145f, z), new Vector3(0.036f, 0.01f, 0.036f), Solid("#8794b2"));
            }
            archMat = Own(new Material(baseMaterial) { name = "Gate arch", color = Teal });
            ringMat = Own(new Material(baseMaterial) { name = "Gate ring", color = Teal });
            var archY = stageTop + 0.15f;
            Arch("Gate arch", new Vector3(0, archY, z), 0.1f, 0.011f, archMat);
            Arch("Gate arch inner", new Vector3(0, archY, z), 0.086f, 0.004f, Solid(ToHex(Gold)));
            gem = Box("Gate gem", new Vector3(0, archY + 0.118f, z), Vector3.one * 0.016f, Solid(ToHex(Gold)), Quaternion.Euler(45, 0, 45));
            FloorRing("Gate ring", new Vector3(0, stageTop + 0.001f, z), 0.13f, 0.045f, 0.004f, ringMat);
        }

        // ---------- helpers ----------

        Transform Box(string name, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }

        LineRenderer FloorRing(string name, Vector3 center, float rx, float rz, float width, Material material)
        {
            var line = NewLine(name, material, width);
            line.transform.localPosition = center;
            line.transform.localRotation = Quaternion.Euler(90, 0, 0); // draw in local XY, lying flat on the board
            line.alignment = LineAlignment.TransformZ;
            line.loop = true;
            const int n = 48;
            line.positionCount = n;
            for (var i = 0; i < n; i++) { var a = i * Mathf.PI * 2 / n; line.SetPosition(i, new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * rz, 0)); }
            return line;
        }

        void Arch(string name, Vector3 center, float radius, float width, Material material)
        {
            var line = NewLine(name, material, width);
            line.transform.localPosition = center;
            line.alignment = LineAlignment.TransformZ;
            const int n = 24;
            line.positionCount = n + 1;
            for (var i = 0; i <= n; i++) { var a = i * Mathf.PI / n; line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0)); }
        }

        LineRenderer NewLine(string name, Material material, float width)
        {
            var line = new GameObject(name, typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(root, false);
            line.useWorldSpace = false;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        Texture2D WindowTexture(Color wall, float lit, System.Random rng)
        {
            // 4 × 4 windows per tile; BoxMesh UVs repeat it every 0.1 m, so a window is 2.5 cm wide.
            const int S = 64, N = 4, cell = S / N;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Windows" };
            owned.Add(tex);
            var px = new Color32[S * S];
            Color32 wallC = wall, on = Gold, off = Hex("#1a2236");
            for (var i = 0; i < px.Length; i++) px[i] = wallC;
            for (var r = 0; r < N; r++)
                for (var c = 0; c < N; c++)
                {
                    var col = rng.NextDouble() < lit ? on : off;
                    for (var y = r * cell + 4; y < r * cell + 11; y++)
                        for (var x = c * cell + 4; x < c * cell + 12; x++) px[y * S + x] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Box standing on its base with three submeshes: 0 top, 1 front/back (±z), 2 sides (±x). UVs are in 0.1 m tiles.</summary>
        static Mesh BoxMesh(float w, float h, float d)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>();
            var tris = new[] { new List<int>(), new List<int>(), new List<int>() };
            float x0 = -w / 2, x1 = w / 2, z0 = -d / 2, z1 = d / 2;
            void Face(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 e, float uw, float uh)
            {
                var s = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(e);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(uw / 0.1f, 0)); uv.Add(new Vector2(uw / 0.1f, uh / 0.1f)); uv.Add(new Vector2(0, uh / 0.1f));
                tris[sub].AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            Face(0, new Vector3(x0, h, z0), new Vector3(x1, h, z0), new Vector3(x1, h, z1), new Vector3(x0, h, z1), w, d);
            Face(1, new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, h, z0), new Vector3(x0, h, z0), w, h); // near (-z)
            Face(1, new Vector3(x1, 0, z1), new Vector3(x0, 0, z1), new Vector3(x0, h, z1), new Vector3(x1, h, z1), w, h); // far (+z)
            Face(2, new Vector3(x0, 0, z1), new Vector3(x0, 0, z0), new Vector3(x0, h, z0), new Vector3(x0, h, z1), d, h); // left (-x)
            Face(2, new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x1, h, z1), new Vector3(x1, h, z0), d, h); // right (+x)
            var mesh = new Mesh { name = "Building" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            mesh.subMeshCount = 3;
            for (var i = 0; i < 3; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        Material Solid(string hex)
        {
            if (solid.TryGetValue(hex, out var m)) return m;
            m = Own(new Material(baseMaterial) { name = "Decor " + hex, color = Hex(hex) });
            solid[hex] = m;
            return m;
        }

        /// <summary>Tracks a runtime material for cleanup and renders both faces (flat rings are seen from above and below in AR).</summary>
        Material Own(Material m)
        {
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0);
            owned.Add(m);
            return m;
        }

        static Color Blend(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));
        static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        static string ToHex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
