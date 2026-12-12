using System.Collections.Generic;
using Runebound.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Runebound.Game
{
    /// <summary>
    /// Hit feedback, display only: a monster that loses HP flashes white for 0.1 s and is knocked back a little, and the
    /// damage floats up as a number (gold when the rune was recognized). Hits are read from HP drops between frames, so it
    /// also works on the multiplayer attacker side where HP arrives from the defender; the shot that just landed (or the
    /// nearest one, for remote shots) decides the colour. Numbers are UI Text on one pooled world-space canvas: UI/Default is
    /// always included in builds, unlike the legacy TextMesh shader.
    /// </summary>
    public sealed partial class ArenaView
    {
        const float FlashSeconds = 0.1f, KickSeconds = 0.18f, NumberSeconds = 0.75f, ImpactMemory = 0.8f;
        const int NumberPool = 12;
        static readonly Color RecognizedNumber = new Color(1f, 0.84f, 0.32f), FreeNumber = new Color(0.62f, 0.94f, 0.97f);
        static readonly Color NumberOutline = new Color(0.11f, 0.15f, 0.27f, 0.9f);

        struct Impact { public Monster Target; public Vector2 Field; public bool Recognized; public float Time; }

        sealed class FloatNumber { public RectTransform Rect; public Text Text; public Vector3 Start; public float Age = NumberSeconds; public Color Color; }

        readonly List<Impact> impacts = new List<Impact>();
        readonly List<FloatNumber> numbers = new List<FloatNumber>();
        readonly Dictionary<int, Material[]> whiteArrays = new Dictionary<int, Material[]>();
        Transform numberCanvas;

        /// <summary>Remembers where a finished shot landed, so the HP drop it caused can pick its colour.</summary>
        void RememberImpact(Projectile p)
            => impacts.Add(new Impact { Target = p.Target, Field = new Vector2(p.TargetX, p.TargetY), Recognized = p.Recognized, Time = clock });

        bool TakeImpact(Monster m)
        {
            var best = -1;
            var bestDistance = 0.15f * 0.15f;
            for (var i = 0; i < impacts.Count; i++)
            {
                if (impacts[i].Target == m) { best = i; break; }
                if (impacts[i].Target != null) continue;
                var d = (impacts[i].Field - new Vector2(m.X, m.Y)).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            if (best < 0) return false;
            var recognized = impacts[best].Recognized;
            impacts.RemoveAt(best);
            return recognized;
        }

        void ForgetOldImpacts()
        {
            for (var i = impacts.Count - 1; i >= 0; i--)
                if (clock - impacts[i].Time > ImpactMemory) impacts.RemoveAt(i);
        }

        /// <summary>Called every frame for a living monster: a drop in HP since last frame is a hit.</summary>
        void CheckHit(MonsterVisual visual, Monster m)
        {
            if (m.Hp < visual.LastHp - 0.01f)
            {
                var recognized = TakeImpact(m);
                Hit(visual, visual.LastHp - m.Hp, recognized);
            }
            visual.LastHp = m.Hp;
        }

        /// <summary>
        /// A monster beaten this frame: its body is gone, the number still shows the blow. On the online attacker side the
        /// last HP seen is all that is known (the defender decides damage), so that is the number shown.
        /// </summary>
        void FinalBlow(MonsterVisual visual, Monster m, bool mirror)
        {
            var recognized = TakeImpact(m);
            ShowNumber(NumberAnchor(visual), Mathf.Max(mirror ? visual.LastHp : visual.LastHp - m.Hp, 1), recognized);
        }

        void Hit(MonsterVisual visual, float damage, bool recognized)
        {
            visual.Flash = FlashSeconds;
            visual.Kick = 1;
            visual.BodyRenderer.sharedMaterials = WhiteMaterials(visual.Colors.Length);
            ShowNumber(NumberAnchor(visual), damage, recognized);
            sound?.Play(recognized ? RuneAudio.Sfx.HitRune : RuneAudio.Sfx.Hit, 1, Random.Range(0.92f, 1.08f));
        }

        static Vector3 NumberAnchor(MonsterVisual visual) => visual.Root.localPosition + visual.Bar.localPosition + Vector3.up * visual.Radius * 0.4f;

        /// <summary>Ends the white flash and eases the knock-back; read by Animate for the body offset.</summary>
        void TickHit(MonsterVisual visual, float dt)
        {
            if (visual.Flash > 0)
            {
                visual.Flash -= dt;
                if (visual.Flash <= 0) visual.BodyRenderer.sharedMaterials = visual.Colors;
            }
            if (visual.Kick > 0) visual.Kick = Mathf.Max(0, visual.Kick - dt / KickSeconds);
        }

        Material[] WhiteMaterials(int count)
        {
            if (whiteArrays.TryGetValue(count, out var array)) return array;
            array = new Material[count];
            for (var i = 0; i < count; i++) array[i] = Mat("#ffffff");
            whiteArrays[count] = array;
            return array;
        }

        void ShowNumber(Vector3 localPosition, float damage, bool recognized)
        {
            EnsureNumbers();
            var number = numbers[0];
            foreach (var n in numbers) if (n.Age > number.Age) number = n; // a free one, or else the oldest
            number.Age = 0;
            number.Start = localPosition;
            number.Color = recognized ? RecognizedNumber : FreeNumber;
            number.Text.text = Mathf.Max(1, Mathf.RoundToInt(damage)).ToString();
            number.Text.fontSize = recognized ? 40 : 34;
            number.Rect.gameObject.SetActive(true);
            TickNumber(number, 0);
        }

        void TickNumbers(float dt)
        {
            foreach (var n in numbers)
            {
                if (n.Age >= NumberSeconds) continue;
                n.Age += dt;
                if (n.Age >= NumberSeconds) { n.Rect.gameObject.SetActive(false); continue; }
                TickNumber(n, dt);
            }
        }

        static void TickNumber(FloatNumber n, float dt)
        {
            var t = n.Age / NumberSeconds;
            var rise = 1 - (1 - t) * (1 - t);                               // fast up, then settles
            n.Rect.localPosition = n.Start + Vector3.up * (0.035f * rise);
            var pop = t < 0.15f ? Mathf.Lerp(1.5f, 1f, t / 0.15f) : 1f;     // pops in, then normal size
            n.Rect.localScale = Vector3.one * (0.00065f * pop);
            var color = n.Color;
            color.a = t < 0.6f ? 1 : 1 - (t - 0.6f) / 0.4f;
            n.Text.color = color;
        }

        void EnsureNumbers()
        {
            if (numberCanvas != null) return;
            numbers.Clear();
            var go = new GameObject("Damage numbers", typeof(RectTransform), typeof(Canvas));
            numberCanvas = go.transform;
            numberCanvas.SetParent(root, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewCamera;
            canvas.sortingOrder = 10;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (var i = 0; i < NumberPool; i++)
            {
                var label = new GameObject("Damage", typeof(RectTransform), typeof(Text), typeof(Outline));
                var rect = (RectTransform)label.transform;
                rect.SetParent(numberCanvas, false);
                rect.sizeDelta = new Vector2(160, 60);
                var text = label.GetComponent<Text>();
                text.font = font;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter;
                text.raycastTarget = false;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                var outline = label.GetComponent<Outline>();
                outline.effectColor = NumberOutline;
                outline.effectDistance = new Vector2(2.5f, -2.5f);
                label.SetActive(false);
                numbers.Add(new FloatNumber { Rect = rect, Text = text });
            }
        }

        /// <summary>Numbers face the camera, like HP bars.</summary>
        void FaceNumbers(Camera cam)
        {
            foreach (var n in numbers)
                if (n.Age < NumberSeconds) n.Rect.rotation = Quaternion.LookRotation(n.Rect.position - cam.transform.position, cam.transform.up);
        }

        /// <summary>Editor lineup capture: shows a hit on a previewed monster a moment after it lands.</summary>
        public void PreviewHit(Transform monster, float damage, bool recognized, float secondsAfter)
        {
            foreach (var visual in previews)
            {
                if (visual.Root != monster) continue;
                Hit(visual, damage, recognized);
                TickHit(visual, secondsAfter);
                foreach (var n in numbers) if (n.Age < NumberSeconds) { n.Age += secondsAfter; TickNumber(n, secondsAfter); }
            }
        }
    }
}
