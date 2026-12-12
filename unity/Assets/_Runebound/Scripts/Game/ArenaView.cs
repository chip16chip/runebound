using System.Collections.Generic;
using Runebound.Gameplay;
using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// Renders a GameSession on the arena board. Normalized field coordinates map onto the board:
    /// x 0..1 across its width, y from the far edge (top of the reference screen) to the gate.
    /// Everything is parented to the arena so it follows the AR anchor.
    /// </summary>
    public sealed partial class ArenaView : MonoBehaviour
    {
        public Transform arena;
        public Material baseMaterial;
        public float boardWidth = 0.56f;
        public float farZ = 0.43f;
        public float gateZ = -0.216f;
        public float shotHeight = 0.07f;
        public Camera viewCamera;

        readonly Dictionary<Monster, MonsterVisual> monsters = new Dictionary<Monster, MonsterVisual>();
        readonly Dictionary<Projectile, ShotVisual> shots = new Dictionary<Projectile, ShotVisual>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        // Reused every frame so Render allocates nothing in steady play (fewer GC pauses on the phone).
        readonly HashSet<Monster> aliveMonsters = new HashSet<Monster>();
        readonly HashSet<Projectile> liveShots = new HashSet<Projectile>();
        readonly List<Monster> goneMonsters = new List<Monster>();
        readonly List<Projectile> goneShots = new List<Projectile>();
        Transform root;
        float clock;
        ArenaDecor decor;
        /// <summary>Game sound, set by MatchController; null in editor captures. Audio follows what is drawn, so it also works on the online attacker side.</summary>
        [System.NonSerialized] public RuneAudio sound;
        float lastGateHp = -1;

        void Start()
        {
            // Campus dressing (buildings, courtyard, stage gate). Display only, built once under the arena.
            if (arena != null && baseMaterial != null) decor = new ArenaDecor(arena, baseMaterial, this);
        }

        sealed class MonsterVisual
        {
            public Transform Root, Body, Bar, BarFill;
            public MeshRenderer BodyRenderer; public Material[] Colors;
            public Transform AuraOuter, AuraInner; // bosses only
            public float Yaw, Radius, LastHp, Flash, Kick;
        }
        readonly List<MonsterVisual> previews = new List<MonsterVisual>();
        sealed class ShotVisual { public Transform Root; public Vector3 Position; }

        public Vector3 ToLocal(float x, float y, float height = 0)
        {
            var z = farZ - y * (farZ - gateZ) / GameRules.GateY;
            return new Vector3((x - 0.5f) * boardWidth, height, z);
        }

        /// <summary>Converts a point on the board plane (arena local) back to normalized field coordinates.</summary>
        public Vector2 ToField(Vector3 local)
        {
            return new Vector2(local.x / boardWidth + 0.5f, (farZ - local.z) * GameRules.GateY / (farZ - gateZ));
        }

        void EnsureRoot()
        {
            if (root != null) return;
            root = new GameObject("Gameplay View").transform;
            root.SetParent(arena, false);
        }

        public void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            root = null;
            monsters.Clear(); shots.Clear();
            fx = null; // destroyed with the root
            numberCanvas = null; numbers.Clear(); impacts.Clear(); previews.Clear();
            lastGateHp = -1;
        }

        public void Render(GameSession session, float dt)
        {
            EnsureRoot();
            clock += dt;
            // Gate hit, read from the gate HP itself: GameSession.GateHit does not fire on the online attacker side.
            var gateHit = lastGateHp >= 0 && session.Hp < lastGateHp - 0.01f;
            lastGateHp = session.Hp;
            if (gateHit) sound?.Play(RuneAudio.Sfx.Gate);
            // Shots that landed this frame first: the HP drops below look up their colour.
            liveShots.Clear();
            for (var i = 0; i < session.Projectiles.Count; i++) liveShots.Add(session.Projectiles[i]);
            goneShots.Clear();
            foreach (var pair in shots)
                if (!liveShots.Contains(pair.Key)) goneShots.Add(pair.Key);
            foreach (var gone in goneShots)
            {
                RememberImpact(gone);
                var shot = shots[gone];
                Puff(shot.Position, ShotColor(gone)); // the shot lands: a few sparks in its colour
                Destroy(shot.Root.gameObject);
                shots.Remove(gone);
            }
            ForgetOldImpacts();

            aliveMonsters.Clear();
            for (var i = 0; i < session.Monsters.Count; i++) aliveMonsters.Add(session.Monsters[i]);
            var defeated = 0;
            goneMonsters.Clear();
            foreach (var pair in monsters)
                if (!aliveMonsters.Contains(pair.Key)) goneMonsters.Add(pair.Key);
            foreach (var gone in goneMonsters)
            {
                var beaten = session.Config.Mirror
                    // Online attacker: HP arrives clamped above 0, so a monster that vanished was beaten unless it was at the
                    // gate in the same state update that lowered the gate HP.
                    ? !(gateHit && gone.Y >= GameRules.GateY - 0.05f)
                    : gone.Hp <= 0 && gone.Y <= GameRules.GateY; // beaten before reaching the gate
                if (beaten) defeated++;
                var visual = monsters[gone];
                if (beaten) FinalBlow(visual, gone, session.Config.Mirror);
                if (beaten) sound?.Play(gone.Boss ? RuneAudio.Sfx.BossKill : RuneAudio.Sfx.Kill, 1, Random.Range(0.95f, 1.05f));
                Burst(visual.Root.localPosition, beaten ? GameRules.Monsters[gone.Tier].Color : "#ff8d9a");
                Destroy(visual.Root.gameObject);
                monsters.Remove(gone);
            }
            var spawned = false;
            for (var i = 0; i < session.Monsters.Count; i++)
            {
                var m = session.Monsters[i];
                if (!monsters.TryGetValue(m, out var visual)) { monsters[m] = visual = CreateMonster(m); spawned = true; }
                var radius = Radius(m);
                visual.Root.localPosition = ToLocal(m.X, m.Y, radius);
                CheckHit(visual, m);
                TickHit(visual, dt);
                Animate(visual, m, radius, dt);
                var fraction = Mathf.Clamp01(m.Hp / m.MaxHp);
                visual.BarFill.localScale = new Vector3(fraction, 1, 1);
                visual.BarFill.localPosition = new Vector3((fraction - 1) * 0.5f, 0, -0.01f);
            }

            for (var i = 0; i < session.Projectiles.Count; i++)
            {
                var p = session.Projectiles[i];
                if (!shots.TryGetValue(p, out var visual))
                {
                    shots[p] = visual = CreateShot(p);
                    // The defender hears their own shot at once from MatchController.Fire; bot or remote shots play here, softer.
                    if (session.Config.Role == Role.Attacker) sound?.Play(p.Recognized ? RuneAudio.Sfx.ShotRune : RuneAudio.Sfx.ShotFree, 0.6f);
                }
                var target = ToLocal(p.TargetX, p.TargetY, shotHeight);
                visual.Position += (target - visual.Position) * Mathf.Min(1, dt * 9);
                visual.Root.localPosition = visual.Position;
                visual.Root.localScale = Vector3.one * (0.09f * (0.7f + p.Progress * 0.45f));
            }

            TickNumbers(dt);
            decor?.Tick(dt, Mathf.Clamp01(session.Hp / 100f), spawned, defeated, viewCamera);
            // The balcony crowd cheers with the same trigger as its jump (RuneAudio spaces cheers at least 2 s apart); softer when the gate is low.
            if (decor != null && defeated > 0) sound?.Play(RuneAudio.Sfx.CheerSmall, session.Hp < 30 ? 0.6f : 1f);
        }

        /// <summary>
        /// Walk cycle, display only: hops with a squash on landing, rocks side to side and turns to face where it walks.
        /// The HP bar sits on the root, so it stays level.
        /// </summary>
        void Animate(MonsterVisual visual, Monster m, float radius, float dt)
        {
            var phase = clock * (m.Boss ? 4.5f : 7f) + m.Wiggle;
            var hop = Mathf.Abs(Mathf.Sin(phase));             // 0 on the ground, 1 at the top of a hop
            var squash = 0.92f + 0.12f * hop;                  // flat on landing, a little tall in the air
            var spread = 1.05f - 0.07f * hop;
            squash *= 1 - 0.14f * visual.Kick;                 // a hit flattens it for a moment...
            spread *= 1 + 0.1f * visual.Kick;
            visual.Body.localScale = new Vector3(spread, squash, spread) * radius;
            visual.Body.localPosition = new Vector3(0, (0.16f * hop + squash - 1) * radius, 0.3f * visual.Kick * radius); // ...and pushes it back (+z, away from the gate); feet stay on the board
            var targetYaw = FacingYaw(m);
            visual.Yaw = dt <= 0 ? targetYaw : Mathf.LerpAngle(visual.Yaw, targetYaw, Mathf.Min(1, dt * 6));
            var roll = Mathf.Sin(phase * 0.5f) * 9f;
            visual.Body.localRotation = Quaternion.Euler(0, visual.Yaw, roll);
            if (visual.AuraOuter != null)
            {
                // Boss aura: two rings turning opposite ways under its feet, breathing slowly.
                var breathe = 1 + 0.06f * Mathf.Sin(clock * 3);
                visual.AuraOuter.localRotation = Quaternion.Euler(0, clock * 55, 0);
                visual.AuraOuter.localScale = Vector3.one * radius * breathe;
                visual.AuraInner.localRotation = Quaternion.Euler(0, -clock * 80, 0);
            }
        }

        /// <summary>Yaw that turns the face (-z) along the walking direction on the board.</summary>
        float FacingYaw(Monster m)
        {
            var dir = new Vector3(m.DirX * boardWidth, 0, -m.DirY * (farZ - gateZ) / GameRules.GateY);
            if (dir.sqrMagnitude < 1e-8f) return 0;
            return Quaternion.LookRotation(-dir).eulerAngles.y;
        }

        /// <summary>Size grows with tier so waves read as varied; bosses are 1.7x larger.</summary>
        static float Radius(Monster m) => (0.022f + m.Tier * 0.0026f) * (m.Boss ? 1.7f : 1f);

        MonsterVisual CreateMonster(Monster m)
        {
            var kind = GameRules.Monsters[m.Tier];
            var radius = Radius(m);
            var monster = new GameObject(m.Boss ? "Boss " + kind.Name : kind.Name).transform;
            monster.SetParent(root, false);
            var body = BuildMonsterBody(m.Tier, m.Boss, monster, out var bodyRenderer); // per-kind shape from the Looks table, in body-radius units
            body.localScale = Vector3.one * radius;
            var bar = new GameObject("HP").transform;
            bar.SetParent(monster, false);
            bar.localPosition = new Vector3(0, (BarTop(m.Tier, m.Boss) + 0.35f) * radius, 0); // just above ears, horns, hats and crowns
            bar.localScale = new Vector3(m.Boss ? 3.2f : 2.4f, m.Boss ? 0.32f : 0.24f, 1) * radius; // display only: bosses get a wider bar
            var frame = Primitive(PrimitiveType.Quad, m.Boss ? "#ffd68a" : "#68e1db"); // thin border behind the bar
            frame.SetParent(bar, false);
            frame.localPosition = new Vector3(0, 0, 0.005f);
            frame.localScale = new Vector3(1.08f, 1.35f, 1);
            var back = Primitive(PrimitiveType.Quad, "#122039");
            back.SetParent(bar, false);
            var fill = new GameObject("Fill").transform;
            fill.SetParent(bar, false);
            var fillQuad = Primitive(PrimitiveType.Quad, m.Boss ? "#ff6b6b" : "#7ce2a9");
            fillQuad.SetParent(fill, false);
            return new MonsterVisual
            {
                Root = monster, Body = body, Bar = bar, BarFill = fill, Yaw = FacingYaw(m),
                BodyRenderer = bodyRenderer, Colors = bodyRenderer.sharedMaterials, Radius = radius, LastHp = m.Hp,
                AuraOuter = m.Boss ? BuildAura(monster, radius, true) : null,
                AuraInner = m.Boss ? BuildAura(monster, radius, false) : null,
            };
        }

        /// <summary>Editor lineup capture: places one monster of a kind on the board, HP bar included.</summary>
        public Transform PreviewMonster(int tier, bool boss, Vector3 localPosition)
        {
            EnsureRoot();
            var hp = GameRules.Monsters[tier].Hp;
            EnsureNumbers();
            var visual = CreateMonster(new Monster { Tier = tier, Boss = boss, Hp = hp, MaxHp = hp });
            previews.Add(visual);
            visual.Root.localPosition = localPosition + Vector3.up * Radius(new Monster { Tier = tier, Boss = boss });
            return visual.Root;
        }

        ShotVisual CreateShot(Projectile p)
        {
            var shotRoot = new GameObject("Shot " + p.Id).transform;
            shotRoot.SetParent(root, false);
            var material = Mat(p.Recognized ? "#ffe3a1" : "#77dfea");
            var color = ShotColor(p);
            foreach (var stroke in p.Shape)
            {
                if (stroke.Length < 2) continue;
                var points = new Vector3[stroke.Length];
                for (var i = 0; i < stroke.Length; i++) points[i] = new Vector3(stroke[i].X, -stroke[i].Y, 0);
                AddGlow(shotRoot, points, color); // soft wide halo behind the solid stroke
                var line = new GameObject("Stroke", typeof(LineRenderer)).GetComponent<LineRenderer>();
                line.transform.SetParent(shotRoot, false);
                line.useWorldSpace = false;
                line.sharedMaterial = material;
                line.widthMultiplier = 0.007f; // thicker so the spell reads on a phone, especially in AR
                line.numCapVertices = 4;
                line.numCornerVertices = 3;
                line.positionCount = points.Length;
                line.SetPositions(points);
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var start = ToLocal(0.5f, 0.76f, shotHeight);
            shotRoot.localPosition = start;
            AddTrail(shotRoot, color);
            return new ShotVisual { Root = shotRoot, Position = start };
        }

        void LateUpdate()
        {
            // Shots and HP bars face the active camera so drawn shapes stay readable from any angle.
            var cam = viewCamera;
            if (cam == null || root == null) return;
            foreach (var shot in shots.Values) shot.Root.rotation = Quaternion.LookRotation(shot.Root.position - cam.transform.position, cam.transform.up);
            foreach (var m in monsters.Values) m.Bar.rotation = Quaternion.LookRotation(m.Bar.position - cam.transform.position, cam.transform.up);
            FaceNumbers(cam);
        }

        static Color ShotColor(Projectile p) => Hex(p.Recognized ? "#ffd68a" : "#68e1db");

        Transform Primitive(PrimitiveType type, string color)
        {
            var go = GameObject.CreatePrimitive(type);
            var collider = go.GetComponent<Collider>();
            if (collider) { if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider); }
            go.GetComponent<Renderer>().sharedMaterial = Mat(color);
            return go.transform;
        }

        Material Mat(string hex)
        {
            if (materials.TryGetValue(hex, out var material)) return material;
            ColorUtility.TryParseHtmlString(hex, out var color);
            material = new Material(baseMaterial) { name = "Runtime " + hex, color = color };
            materials[hex] = material;
            return material;
        }

        void OnDestroy()
        {
            foreach (var material in materials.Values) Destroy(material);
            decor?.Destroy();
        }
    }
}

