using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// Glow and particles, display only. Shots get a wide soft line behind the solid stroke and a fading trail; deaths and
    /// gate hits burst from ONE shared ParticleSystem (9 rays like the HTML reference, scattered sparks and a flash), and a
    /// landing shot puffs a few sparks. Soft effects use UI/Default: it is always included in builds, blends alpha and takes
    /// per-particle vertex colours, so a single system serves every monster colour. Its depth test is the global
    /// unity_GUIZTestMode, which the material overrides to LessEqual so effects stay behind nearer monsters.
    /// </summary>
    public sealed partial class ArenaView
    {
        const float GlowWidth = 0.024f, TrailWidth = 0.03f, TrailSeconds = 0.28f;

        Material fxDot, fxLine;
        ParticleSystem fx;

        Material FxMaterial(bool line)
        {
            if (line && fxLine != null) return fxLine;
            if (!line && fxDot != null) return fxDot;
            var shader = Shader.Find("UI/Default");
            var material = new Material(shader) { name = line ? "Fx line" : "Fx dot", mainTexture = SoftTexture(line), renderQueue = 3100 };
            material.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            materials["fx:" + (line ? "line" : "dot")] = material; // destroyed with the other runtime materials
            if (line) fxLine = material; else fxDot = material;
            return material;
        }

        /// <summary>Soft white texture: a round dot for particles, or a band soft across its width (v) for lines and trails.</summary>
        static Texture2D SoftTexture(bool line)
        {
            const int size = 32;
            var texture = new Texture2D(line ? 4 : size, size, TextureFormat.RGBA32, false) { name = line ? "Fx soft band" : "Fx soft dot", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (var y = 0; y < size; y++)
                for (var x = 0; x < texture.width; x++)
                {
                    var dy = (y + 0.5f) / size * 2 - 1;
                    var dx = line ? 0 : (x + 0.5f) / size * 2 - 1;
                    var d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    var a = Mathf.Pow(1 - d, 1.6f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Soft wide copy of a stroke drawn just behind it (shots face the camera, so +z is behind).</summary>
        void AddGlow(Transform shotRoot, Vector3[] points, Color color)
        {
            var glow = new GameObject("Glow", typeof(LineRenderer)).GetComponent<LineRenderer>();
            glow.transform.SetParent(shotRoot, false);
            glow.transform.localPosition = new Vector3(0, 0, 0.02f);
            glow.useWorldSpace = false;
            glow.sharedMaterial = FxMaterial(true);
            glow.widthMultiplier = GlowWidth;
            glow.numCapVertices = 4;
            glow.numCornerVertices = 3;
            glow.startColor = glow.endColor = new Color(color.r, color.g, color.b, 0.55f);
            glow.positionCount = points.Length;
            glow.SetPositions(points);
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Fading trail behind a flying shot. Added after the shot is placed so it does not streak from the origin.</summary>
        void AddTrail(Transform shotRoot, Color color)
        {
            var trail = shotRoot.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = FxMaterial(true);
            trail.time = TrailSeconds;
            trail.minVertexDistance = 0.004f;
            trail.widthMultiplier = TrailWidth;
            trail.widthCurve = AnimationCurve.Linear(0, 1, 1, 0);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(color, 0), new GradientColorKey(color, 1) },
                new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0, 1) });
            trail.colorGradient = gradient;
            trail.numCapVertices = 2;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.Clear();
        }

        ParticleSystem Fx()
        {
            if (fx != null) return fx;
            var go = new GameObject("Fx particles");
            go.transform.SetParent(root, false);
            go.SetActive(false); // configure before it wakes up
            fx = go.AddComponent<ParticleSystem>();
            var main = fx.main;
            main.playOnAwake = false;
            main.loop = true; // always running, emits nothing by itself: Emit() adds the particles
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // follows the AR anchor with the arena
            main.gravityModifier = 0.06f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = fx.emission;
            emission.enabled = false;
            var shape = fx.shape;
            shape.enabled = false;
            var size = fx.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0.2f));
            var colour = fx.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0, 1) });
            colour.color = fade;
            var drag = fx.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.5f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = FxMaterial(false);
            renderer.renderMode = ParticleSystemRenderMode.Stretch; // sparks read as short rays
            renderer.lengthScale = 1.4f;
            renderer.velocityScale = 0.06f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(true);
            fx.Play();
            return fx;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;

        void Emit(Vector3 position, Vector3 velocity, float size, float life, Color color)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position, velocity = velocity, startSize = size, startLifetime = life, startColor = color,
                applyShapeToPosition = false,
            };
            Fx().Emit(p, 1);
        }

        /// <summary>Monster beaten or reaching the gate: flash, 9 rays around it and scattered sparks in its colour.</summary>
        void Burst(Vector3 position, string colorHex)
        {
            var color = Hex(colorHex);
            var bright = Color.Lerp(color, Color.white, 0.45f);
            Emit(position, Vector3.zero, 0.075f, 0.16f, new Color(1, 1, 1, 0.85f));
            var turn = Random.value * Mathf.PI * 2;
            for (var i = 0; i < 9; i++)
            {
                var a = turn + i * Mathf.PI * 2 / 9;
                Emit(position, new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a)) * 0.42f, 0.016f, 0.42f, bright);
            }
            for (var i = 0; i < 14; i++)
            {
                var dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.2f;
                Emit(position, dir * Random.Range(0.08f, 0.26f), Random.Range(0.008f, 0.016f), Random.Range(0.4f, 0.7f), i % 3 == 0 ? Color.white : color);
            }
        }

        /// <summary>A shot landing: a small puff of sparks in the shot colour.</summary>
        void Puff(Vector3 position, Color color)
        {
            for (var i = 0; i < 7; i++)
            {
                var dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y);
                Emit(position, dir * Random.Range(0.06f, 0.16f), Random.Range(0.007f, 0.012f), Random.Range(0.25f, 0.4f), color);
            }
        }

        /// <summary>Editor lineup capture: a burst and a sample shot, advanced a little so the particles are spread.</summary>
        public void PreviewEffects(Vector3 burstAt, string burstColor, Vector3 shotAt, bool recognized, float secondsAfter)
        {
            EnsureRoot();
            Burst(burstAt, burstColor);
            Fx().Simulate(secondsAfter, true, false);
            var ring = new Gameplay.Vec2[25];
            for (var i = 0; i < ring.Length; i++)
            {
                var a = i * Mathf.PI * 2 / (ring.Length - 1);
                ring[i] = new Gameplay.Vec2(Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.4f);
            }
            var shot = CreateShot(new Gameplay.Projectile { Id = 999, Shape = new[] { ring }, Recognized = recognized });
            shot.Root.localPosition = shotAt;
            shot.Root.localScale = Vector3.one * 0.09f;
            shot.Root.rotation = Quaternion.LookRotation(Vector3.forward);
        }
    }
}
