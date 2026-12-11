using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Runebound.Game
{
    /// <summary>
    /// Cheering students on the campus buildings: random balconies with students waving or jumping, pairs leaning
    /// out of windows with a banner, a few heads peeking out, and speech bubbles. Display only; it reacts to
    /// monsters being defeated and goes quiet when the gate is low. Students are exaggerated (about 3 cm) so they
    /// still read on a 0.6 × 0.9 m AR board, and capped so the phone stays light.
    /// </summary>
    public sealed partial class ArenaDecor
    {
        const int MaxStudents = 26, MaxPerBuilding = 7, MaxBubbles = 6;
        const float Row = 0.025f; // one floor: the window texture has 4 rows per 0.1 m

        static readonly string[] Shirts = { "#f2f4f8", "#f2f4f8", "#5b8def", "#ffbd74", "#92e5bf", "#e6a9ec", "#ff8d9a" };
        static readonly string[] Skins = { "#f1c9a5", "#e0ac7e", "#c68a5e" };
        static readonly string[] Hairs = { "#1b1b22", "#3a2a20", "#5a3a24" };
        static readonly string[] Slogans = { "CỐ LÊN!", "BẢO VỆ CỔNG!", "RUNEBOUND", "IUH QUYẾT THẮNG", "VẼ ĐẸP LÊN!" };
        static readonly string[] BannerColors = { "#ffd68a", "#68e1db", "#ff8d9a", "#f2f4f8" };
        static readonly string[] Cheers = { "Cố lên!", "Hú hú!", "Bắn đi!", "Đỉnh quá!", "Yeahhh!" };

        enum Pose { Wave, Jump, Hold, Peek }

        sealed class Student { public Transform Root, Left, Right; public Pose Pose; public float BaseY, Phase, Speed; }
        sealed class Bubble { public Transform Quad; public float Clock; }
        sealed class Banner { public Transform Quad; public Quaternion Rest; public float Phase; }

        readonly List<Student> crowd = new List<Student>();
        readonly List<Bubble> bubbles = new List<Bubble>();
        readonly List<Banner> banners = new List<Banner>();
        readonly Dictionary<string, Material> labels = new Dictionary<string, Material>();
        float hype;
        int buildingLimit = MaxStudents;

        /// <summary>The courtyard-facing wall of a building: points are origin + along·u + up·y + out·o.</summary>
        struct Facade
        {
            public Vector3 Origin, Along, Out; public float Width;
            public Vector3 Point(float u, float y, float o) => Origin + Along * u + Vector3.up * y + Out * o;
        }

        static Facade FacadeOf(Building b)
        {
            // Matches BoxMesh UVs, so u lines up with the window columns: back row faces -z, left column +x, right column -x.
            if (b.X < -0.3f) return new Facade { Origin = new Vector3(b.X + b.W / 2, GroundTop, b.Z - b.D / 2), Along = Vector3.forward, Out = Vector3.right, Width = b.D };
            if (b.X > 0.3f) return new Facade { Origin = new Vector3(b.X - b.W / 2, GroundTop, b.Z + b.D / 2), Along = Vector3.back, Out = Vector3.left, Width = b.D };
            return new Facade { Origin = new Vector3(b.X - b.W / 2, GroundTop, b.Z - b.D / 2), Along = Vector3.right, Out = Vector3.back, Width = b.W };
        }

        void BuildCrowd()
        {
            var rng = new System.Random();
            var order = new List<int>();
            for (var i = 0; i < Campus.Length; i++) if (Campus[i].H >= 0.1f && Campus[i].Z < 0.7f) order.Add(i); // skip low cut-away blocks and Nhà V behind the hall
            for (var i = order.Count - 1; i > 0; i--) { var j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            // The back row faces the player's camera, so it is filled first (the hall, Nhà E, is Campus[0]).
            order.Sort((a, b) => (Campus[a].Z > 0.45f ? 0 : 1).CompareTo(Campus[b].Z > 0.45f ? 0 : 1));
            order.Remove(0); order.Insert(0, 0);

            foreach (var index in order)
            {
                if (crowd.Count >= MaxStudents) break;
                buildingLimit = Mathf.Min(MaxStudents, crowd.Count + MaxPerBuilding);
                var b = Campus[index];
                var f = FacadeOf(b);
                var maxRow = Mathf.Min(Mathf.FloorToInt(b.H / Row) - 1, 5);
                if (maxRow < 1) continue;
                var busy = new HashSet<int>();
                var balconies = maxRow >= 4 && rng.NextDouble() < 0.5 ? 2 : 1;
                for (var k = 0; k < balconies; k++)
                {
                    var r = 1 + rng.Next(maxRow);
                    if (busy.Contains(r)) continue;
                    busy.Add(r); busy.Add(r + 1); // students on a balcony stand taller than one floor
                    var len = f.Width * (0.4f + (float)rng.NextDouble() * 0.4f);
                    Balcony(f, r * Row, (f.Width - len) * (float)rng.NextDouble(), len, rng);
                }
                var windows = Mathf.FloorToInt(f.Width / 0.025f);
                for (var r = 1; r <= maxRow && crowd.Count < buildingLimit; r++)
                {
                    if (busy.Contains(r)) continue;
                    var roll = rng.NextDouble();
                    if (roll < 0.45 && windows >= 3) BannerPair(f, r, rng.Next(windows - 2), rng);
                    else if (roll < 0.75) Peeker(f, r, rng.Next(windows), rng);
                }
            }
        }

        void Balcony(Facade f, float y, float start, float len, System.Random rng)
        {
            var n = Mathf.Min(Mathf.Clamp(Mathf.RoundToInt(len / 0.024f), 1, 5), buildingLimit - crowd.Count);
            if (n <= 0) return; // no empty balconies
            var rotation = Quaternion.LookRotation(f.Out);
            var mid = start + len / 2;
            Box("Balcony", f.Point(mid, y + 0.0015f, 0.006f), new Vector3(len, 0.003f, 0.012f), Solid("#56658a"), rotation);
            Box("Balcony rail", f.Point(mid, y + 0.0055f, 0.0115f), new Vector3(len, 0.006f, 0.001f), Solid("#9aa6c0"), rotation);
            Box("Balcony bar", f.Point(mid, y + 0.009f, 0.0115f), new Vector3(len + 0.002f, 0.0015f, 0.0025f), Solid("#c9d3e6"), rotation);
            for (var i = 0; i < n; i++)
            {
                var u = n == 1 ? mid : start + 0.006f + i * (len - 0.012f) / (n - 1);
                var s = NewStudent(f.Point(u, y + 0.003f, 0.006f), rotation, true, rng);
                s.Pose = rng.NextDouble() < 0.6 ? Pose.Wave : Pose.Jump;
                if (rng.NextDouble() < 0.35) AddBubble(s, rng);
            }
        }

        void BannerPair(Facade f, int row, int column, System.Random rng)
        {
            if (crowd.Count + 2 > buildingLimit) return;
            var rotation = Quaternion.LookRotation(f.Out);
            var y = row * Row;
            float u0 = (column + 0.5f) * 0.025f, u1 = (column + 2.5f) * 0.025f;
            foreach (var u in new[] { u0, u1 })
            {
                var s = NewStudent(f.Point(u, y - 0.006f, 0.002f), rotation, false, rng);
                s.Pose = Pose.Hold;
            }
            var color = BannerColors[rng.Next(BannerColors.Length)];
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.name = "Banner";
            quad.transform.SetParent(root, false);
            quad.transform.localPosition = f.Point((u0 + u1) / 2, y + 0.008f, 0.011f);
            quad.transform.localRotation = Quaternion.LookRotation(-f.Out); // the quad's visible side faces the courtyard
            quad.transform.localScale = new Vector3(u1 - u0 + 0.012f, 0.012f, 1);
            quad.GetComponent<Renderer>().sharedMaterial = Label(Slogans[rng.Next(Slogans.Length)], Hex(color), Hex("#1d2744"), false);
            banners.Add(new Banner { Quad = quad.transform, Rest = quad.transform.localRotation, Phase = (float)rng.NextDouble() * 6f });
        }

        void Peeker(Facade f, int row, int column, System.Random rng)
        {
            if (crowd.Count >= buildingLimit) return;
            var s = NewStudent(f.Point((column + 0.5f) * 0.025f, row * Row - 0.006f, 0.002f), Quaternion.LookRotation(f.Out), false, rng);
            s.Pose = Pose.Peek;
            if (rng.NextDouble() < 0.4) AddBubble(s, rng);
        }

        Student NewStudent(Vector3 position, Quaternion rotation, bool full, System.Random rng)
        {
            var t = new GameObject("Student").transform;
            t.SetParent(root, false);
            t.localPosition = position;
            t.localRotation = rotation;
            var shirt = Solid(Shirts[rng.Next(Shirts.Length)]);
            var skin = Solid(Skins[rng.Next(Skins.Length)]);
            if (full) Box("Legs", new Vector3(0, 0.0045f, 0), new Vector3(0.008f, 0.009f, 0.006f), Solid("#24304a"), null, t);
            Box("Body", new Vector3(0, 0.0145f, 0), new Vector3(0.01f, 0.011f, 0.007f), shirt, null, t);
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(t, false);
            head.transform.localPosition = new Vector3(0, 0.025f, 0);
            head.transform.localScale = Vector3.one * 0.01f;
            head.GetComponent<Renderer>().sharedMaterial = skin;
            Box("Hair", new Vector3(0, 0.0292f, -0.0008f), new Vector3(0.0104f, 0.0035f, 0.0095f), Solid(Hairs[rng.Next(Hairs.Length)]), null, t);
            var student = new Student
            {
                Root = t, BaseY = position.y, Phase = (float)rng.NextDouble() * 6.28f, Speed = 5f + (float)rng.NextDouble() * 4f,
                Left = Arm(t, -1, shirt), Right = Arm(t, 1, shirt),
            };
            crowd.Add(student);
            return student;
        }

        Transform Arm(Transform body, int side, Material shirt)
        {
            var pivot = new GameObject(side < 0 ? "Left arm" : "Right arm").transform;
            pivot.SetParent(body, false);
            pivot.localPosition = new Vector3(side * 0.0065f, 0.019f, 0);
            Box("Arm", new Vector3(0, -0.0055f, 0), new Vector3(0.003f, 0.011f, 0.003f), shirt, null, pivot);
            return pivot;
        }

        void AddBubble(Student s, System.Random rng)
        {
            if (bubbles.Count >= MaxBubbles) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.name = "Bubble";
            quad.transform.SetParent(s.Root, false);
            quad.transform.localPosition = new Vector3(0, 0.048f, 0.004f);
            quad.transform.localScale = Vector3.zero;
            quad.GetComponent<Renderer>().sharedMaterial = Label(Cheers[rng.Next(Cheers.Length)], Color.white, Hex("#1d2744"), true);
            bubbles.Add(new Bubble { Quad = quad.transform, Clock = (float)rng.NextDouble() * 4.5f });
        }

        void TickCrowd(float dt, float hp, int defeated, Camera cam)
        {
            if (defeated > 0) { hype = 2.5f; foreach (var b in bubbles) b.Clock = 0; }
            hype = Mathf.Max(0, hype - dt);
            var low = hp < 0.3f && hype <= 0;
            var k = hype > 0 ? 1.8f : low ? 0.45f : 1f;
            foreach (var s in crowd)
            {
                var ph = clock * s.Speed * k + s.Phase;
                var y = s.BaseY;
                switch (s.Pose)
                {
                    case Pose.Wave:
                        Raise(s, 2.5f + 0.5f * Mathf.Sin(ph), 2.5f + 0.5f * Mathf.Sin(ph + 1.5f), low);
                        if (hype > 0) y += Mathf.Abs(Mathf.Sin(ph)) * 0.003f;
                        break;
                    case Pose.Jump:
                        Raise(s, 2.9f + 0.2f * Mathf.Sin(ph * 2), 2.9f + 0.2f * Mathf.Sin(ph * 2 + 1f), low);
                        if (!low) y += Mathf.Abs(Mathf.Sin(ph)) * 0.004f * k;
                        break;
                    case Pose.Hold:
                        // Both arms forward, holding the banner, with a little bounce.
                        s.Left.localRotation = s.Right.localRotation = Quaternion.Euler(-75f + 5f * Mathf.Sin(ph), 0, 0);
                        y += Mathf.Abs(Mathf.Sin(ph * 0.5f)) * 0.0008f * k;
                        break;
                    default:
                        s.Right.localRotation = Quaternion.Euler(0, 0, (low ? 0.3f : 2.7f + 0.4f * Mathf.Sin(ph)) * Mathf.Rad2Deg);
                        s.Left.localRotation = Quaternion.Euler(0, 0, -0.2f * Mathf.Rad2Deg);
                        break;
                }
                var p = s.Root.localPosition; p.y = y; s.Root.localPosition = p;
            }
            foreach (var b in banners) b.Quad.localRotation = b.Rest * Quaternion.Euler(6f * Mathf.Sin(clock * 2f + b.Phase), 0, 0);
            foreach (var b in bubbles)
            {
                b.Clock += dt;
                var c = b.Clock % 4.5f;
                var s = c < 1.6f ? Mathf.Min(1, c * 6) * (c > 1.3f ? Mathf.Max(0, (1.6f - c) / 0.3f) : 1) : 0;
                if (low) s = 0;
                b.Quad.localScale = new Vector3(0.07f * s, 0.0175f * s, 1);
                if (s > 0 && cam != null) b.Quad.rotation = Quaternion.LookRotation(b.Quad.position - cam.transform.position, cam.transform.up);
            }
        }

        /// <summary>Raises both arms to the given angles (radians from hanging down); when the gate is low they hang lower.</summary>
        static void Raise(Student s, float right, float left, bool low)
        {
            if (low) { right = 0.5f + 0.2f * (right - 2.5f); left = 0.5f + 0.2f * (left - 2.5f); }
            s.Right.localRotation = Quaternion.Euler(0, 0, right * Mathf.Rad2Deg);
            s.Left.localRotation = Quaternion.Euler(0, 0, -left * Mathf.Rad2Deg);
        }

        /// <summary>
        /// Renders a short Vietnamese text once into a small texture through a temporary UI camera, so banners and
        /// bubbles need no 3D text shader in the build. Falls back to a plain colour if rendering is not possible.
        /// </summary>
        Material Label(string text, Color background, Color ink, bool bubble)
        {
            var key = text + background;
            if (labels.TryGetValue(key, out var cached)) return cached;
            const int W = 256, H = 64;
            Texture2D texture = null;
            var rig = new GameObject("Label Render");
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            try
            {
                var cam = rig.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = bubble ? Hex("#1d2744") : ink; // a dark frame around the card
                cam.orthographic = true;
                cam.cullingMask = 1 << 5; // UI layer only
                cam.nearClipPlane = 0.1f; cam.farClipPlane = 10f;
                cam.targetTexture = rt;
                var canvasGo = new GameObject("Label Canvas", typeof(Canvas));
                canvasGo.layer = 5;
                canvasGo.transform.SetParent(rig.transform, false);
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                var card = new GameObject("Card", typeof(RectTransform), typeof(Image));
                card.layer = 5;
                card.transform.SetParent(canvasGo.transform, false);
                var cardRect = (RectTransform)card.transform;
                cardRect.anchorMin = Vector2.zero; cardRect.anchorMax = Vector2.one;
                cardRect.offsetMin = new Vector2(5, 5); cardRect.offsetMax = new Vector2(-5, -5);
                card.GetComponent<Image>().color = background;
                var label = new GameObject("Text", typeof(RectTransform), typeof(Text));
                label.layer = 5;
                label.transform.SetParent(card.transform, false);
                var labelRect = (RectTransform)label.transform;
                labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(6, 2); labelRect.offsetMax = new Vector2(-6, -2);
                var t = label.GetComponent<Text>();
                t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                t.text = text; t.color = ink; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 10; t.resizeTextMaxSize = 44;
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                texture = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "Label " + text, wrapMode = TextureWrapMode.Clamp };
                texture.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                texture.Apply(true, true);
                RenderTexture.active = previous;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Runebound.Decor] label render failed, using plain colour: " + e.Message);
                texture = null;
            }
            finally
            {
                rig.SetActive(false);
                Object.Destroy(rig);
                RenderTexture.ReleaseTemporary(rt);
            }
            var material = Own(new Material(baseMaterial) { name = "Label " + text, color = texture != null ? Color.white : background });
            if (texture != null) { owned.Add(texture); material.mainTexture = texture; }
            labels[key] = material;
            return material;
        }
    }
}
