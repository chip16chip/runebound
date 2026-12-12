using System;
using System.Collections.Generic;

namespace Runebound.Gameplay
{
    /// <summary>A 2D point in drawing space. Y grows downward, like the reference canvas.</summary>
    public readonly struct Vec2
    {
        public readonly float X, Y;
        public Vec2(float x, float y) { X = x; Y = y; }
    }

    public enum Role { Defender, Attacker }
    public enum Difficulty { Easy, Hard }

    public sealed class MonsterKind
    {
        public readonly string Name; public readonly float Hp; public readonly float SpeedPx; public readonly string Color;
        public MonsterKind(string name, float hp, float speedPx, string color) { Name = name; Hp = hp; SpeedPx = speedPx; Color = color; }
    }

    public sealed class RuneKind
    {
        public readonly string Id; public readonly string Name; public readonly int Level; public readonly Vec2[] Template;
        public RuneKind(string id, string name, int level, Vec2[] template) { Id = id; Name = name; Level = level; Template = template; }
    }

    public readonly struct Modifiers
    {
        public readonly float Hp, Speed, Gap, Count;
        /// <summary>Monsters enter from the top, left and right edges at varied depths instead of only the far edge.</summary>
        public readonly bool VariedSpawns;
        public Modifiers(float hp, float speed, float gap, float count = 1f, bool variedSpawns = false)
        { Hp = hp; Speed = speed; Gap = gap; Count = count; VariedSpawns = variedSpawns; }
    }

    /// <summary>Where a monster enters and the gate x it walks toward (normalized field units).</summary>
    public readonly struct SpawnPoint
    {
        public readonly float X, Y, TargetX;
        public SpawnPoint(float x, float y, float targetX) { X = x; Y = y; TargetX = targetX; }
    }

    /// <summary>
    /// Rules ported from reference/static/index.html. Positions are normalized: x in field widths,
    /// y in field heights from the top edge. Pixel speeds use the approved 720 px reference height.
    /// </summary>
    public static class GameRules
    {
        public const int Waves = 10;
        public const float ReferenceHeight = 720f;
        public const float GateY = 0.74f;
        public const float SpawnY = -50f / ReferenceHeight;
        public const float MaxSummonY = 0.45f;
        /// <summary>Duel balance 08/12/2026: bigger monsters must be summoned further from the gate (tier 9 → 0.225).</summary>
        public const float SummonDepthPerTier = 0.025f;
        public static float MaxSummonYFor(int tier) => MaxSummonY - SummonDepthPerTier * tier;
        /// <summary>Summon position kept inside the field and the tier's summon depth (the server checks the same y limit).</summary>
        public static Vec2 ClampSummon(int tier, float x, float y) =>
            new Vec2(Math.Max(MinSummonX, Math.Min(MaxSummonX, x)), Math.Max(0, Math.Min(MaxSummonYFor(tier), y)));
        public const float MinSummonX = 0.08f, MaxSummonX = 0.92f;
        public const float DuelSeconds = 120f;
        public const float MaxEnergy = 10f;
        public const float EnergyPerSecond = 1.1f;
        /// <summary>
        /// Day 3 online attacker: summon only with this much energy to spare (about 0.2 s), so network jitter cannot
        /// make the server see the summon before it has regenerated enough. A full meter needs no margin (both cap at 10).
        /// </summary>
        public const float OnlineSummonMargin = 0.25f;
        public static bool CanAffordSummon(float energy, int tier, bool online) =>
            online ? energy >= MaxEnergy - 1e-4f || energy >= Cost(tier) + OnlineSummonMargin : energy >= Cost(tier);
        /// <summary>Tuned 08/12/2026 (reference 12): gate HP restored after each cleared wave.</summary>
        public const float WaveHeal = 25f;
        public const float ProjectileLife = 0.52f;
        public const float RecognitionThreshold = 0.7f;
        public const int MinShotPoints = 5;
        /// <summary>
        /// Added 08/12/2026: phone logs show real runes at complexity >= 0.1 while a quick straight swipe stays
        /// below 0.05 yet the CNN still calls it Kiếm at 0.7-0.9. Below this floor a shot is free drawing.
        /// </summary>
        public const float MinRuneComplexity = 0.1f;

        public static readonly int[] Picks = { 0, 2, 3, 6, 9 };

        public static readonly MonsterKind[] Monsters =
        {
            new MonsterKind("Bé Bông", 26, 22, "#e6a9ec"),
            new MonsterKind("Mầm Mây", 35, 26, "#92e5bf"),
            new MonsterKind("Bí Ngô", 44, 31, "#ffbd74"),
            new MonsterKind("Mèo Bóng", 55, 37, "#9db6fb"),
            new MonsterKind("Sứa Sao", 70, 43, "#a2e9f4"),
            new MonsterKind("Cáo Lửa", 85, 48, "#ff9b8e"),
            new MonsterKind("Tinh Linh", 105, 53, "#bba9ff"),
            new MonsterKind("Nấm Khổng Lồ", 125, 59, "#f2c77d"),
            new MonsterKind("Rồng Con", 155, 66, "#f68f9b"),
            new MonsterKind("Vua Kẹo", 230, 71, "#ffd08a"),
        };

        /// <summary>Model label order; circle replaces the reference heart.</summary>
        public static readonly RuneKind[] Runes =
        {
            new RuneKind("circle", "Vòng tròn", 2, Circle()),
            new RuneKind("lightning", "Tia chớp", 1, P(.2f,.1f, .7f,.1f, .38f,.55f, .8f,.55f, .25f,.95f)),
            new RuneKind("star", "Ngôi sao", 3, Star()),
            new RuneKind("sword", "Kiếm", 3, P(.5f,.04f, .62f,.57f, .5f,.7f, .38f,.57f, .5f,.04f, .5f,.7f, .5f,.95f, .35f,.76f, .65f,.76f)),
            new RuneKind("crown", "Vương miện", 4, P(.12f,.3f, .25f,.7f, .5f,.33f, .75f,.7f, .88f,.3f, .88f,.84f, .12f,.84f, .12f,.3f)),
            new RuneKind("dragon", "Rồng", 5, P(.1f,.75f, .2f,.45f, .4f,.6f, .42f,.24f, .55f,.48f, .72f,.18f, .88f,.35f, .7f,.38f, .86f,.62f, .6f,.7f, .5f,.94f, .3f,.74f, .1f,.75f)),
        };

        /// <summary>Summon cost per pickable tier (reference 2 + tier/2 = 2/3/3/5/6), see <see cref="Cost"/>.</summary>
        static readonly int[] Costs = { 2, 0, 3, 4, 0, 0, 6, 0, 0, 10 };
        public static int Cost(int tier) => Costs[tier];

        /// <summary>Duel bot: one shot every interval at the monster closest to its gate.</summary>
        public const float BotIntervalEasy = 1.6f, BotIntervalHard = 0.85f;
        /// <summary>×1.5 on 10/12/2026 with MonsterHpBoost, then ×1.2 on 12/12/2026 with MonsterHpScale, so the offline duel against the bot keeps its 08/12 balance. Not scaled when MonsterHpScale went 1.2 → 1.75 → 1.35.</summary>
        public const int BotDamageEasy = 47, BotDamageHard = 72;

        /// <summary>Hard modifiers (tuned 08/12/2026): HP, speed, spawn gap and monster count multipliers.</summary>
        public const float HardHp = 1.0f, HardSpeed = 0.8f, HardGap = 0.9f, HardCount = 1.2f;

        public static Modifiers Mod(bool duel, Difficulty difficulty)
        {
            if (duel) return new Modifiers(1f, 1f, 1f);
            // Tuned 08/12/2026 from phone play + tools/balance_sim (reference Hard 1.25/1.2/0.75, Easy 0.8/0.75/1.15).
            // Hard also spawns 1.2x normal monsters from varied edges/depths, a wider tier mix and a boss rush in waves 8-10.
            return difficulty == Difficulty.Hard ? new Modifiers(HardHp, HardSpeed, HardGap, HardCount, true) : new Modifiers(0.7f, 0.7f, 1.2f);
        }

        public static int SpawnCount(int wave) => 2 + wave;
        public static int SpawnCount(int wave, Modifiers mod) => (int)Math.Round(SpawnCount(wave) * mod.Count, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Hard tier mix (08/12/2026): a wider random spread of 3 tiers climbing 0.3 per wave, capped below the boss
        /// tiers, so a wave mixes small and mid monsters instead of one size. Easy keeps <see cref="SpawnTier"/>.
        /// </summary>
        public static int VariedSpawnTier(int wave, double random01) => Math.Min(7, (int)Math.Floor((wave - 1) * 0.3 + random01 * 3));

        /// <summary>Hard only: the last waves end with a boss rush (wave 8: 2, wave 9: 3, wave 10: 4 bosses).</summary>
        public static int BossCount(int wave, Modifiers mod) => mod.VariedSpawns && wave >= FirstBossWave ? wave - FirstBossWave + 2 : 0;
        /// <summary>Normal monsters plus bosses; bosses are the last spawns of the wave.</summary>
        public static int TotalSpawns(int wave, Modifiers mod) => SpawnCount(wave, mod) + BossCount(wave, mod);
        /// <summary>Bosses alternate Rồng Con (8) and Vua Kẹo (9).</summary>
        public static int BossTier(int index) => index % 2 == 0 ? 8 : 9;
        public const int FirstBossWave = 8;
        /// <summary>Spawn gap after each boss is this many normal gaps, so bosses arrive in a spread-out rush.</summary>
        public const float BossGapMultiplier = 2f;
        /// <summary>Boss multipliers on top of the tier: Rồng Con 155 → 523 HP, Vua Kẹo 230 → 776 HP with MonsterHpScale; slower, heavier gate hit.</summary>
        public const float BossHp = 2.5f, BossSpeed = 0.55f, BossGateDamage = 20f;

        /// <summary>
        /// Hard spawn (added 08/12/2026 from phone feedback): half the monsters enter from the top edge at a random
        /// depth down to y = 0.35, a quarter from each side edge at y 0.05–0.45, all walking toward a gate x in 0.3–0.7.
        /// Inputs are independent uniform randoms in [0,1).
        /// </summary>
        public static SpawnPoint VariedSpawn(double side, double along, double depth, double target)
        {
            var targetX = 0.3f + 0.4f * (float)target;
            if (side < 0.5) return new SpawnPoint(0.1f + 0.8f * (float)along, SpawnY + (NearSpawnY - SpawnY) * (float)depth, targetX);
            var y = 0.05f + 0.4f * (float)depth;
            return new SpawnPoint(side < 0.75 ? -SideSpawnInset : 1 + SideSpawnInset, y, targetX);
        }

        public const float NearSpawnY = 0.35f;
        public const float SideSpawnInset = 0.05f;
        public static float SpawnGap(int wave, Modifiers mod) => Math.Max(0.5f, 1.8f - wave * 0.09f) * mod.Gap;
        /// <summary>Tuned 08/12/2026: tiers climb 0.4 per wave (reference 0.96), so wave 10 spawns tiers 3–5.</summary>
        public static int SpawnTier(int wave, double random01) => Math.Min(9, (int)Math.Floor((wave - 1) * 0.4 + random01 * 2));
        /// <summary>Tuned 08/12/2026: no per-wave HP growth (reference +9 %/wave); waves get harder through tier and count.</summary>
        /// <summary>
        /// 10/12/2026: in 1v1 duels (online and offline vs the bot) monsters have 1.5x HP, because a human defender spamming
        /// shots cleared them too easily. Bot damage is scaled by the same factor. Wave defence keeps its 08/12 HP: with the
        /// boost there, balance_sim gave Hard 0 % wins for every player profile (was 65 % for the fastest).
        /// </summary>
        public const float MonsterHpBoost = 1.5f;
        /// <summary>
        /// 12/12/2026: every monster in every mode has more HP, because players on phone and laptop draw fast and
        /// cleared monsters too easily. First 1.2x with bot damage scaled to match; then raised to 1.75x with bot damage
        /// left at the 1.2x values, so the attacker is also stronger in duels (chosen over a bigger energy meter, which
        /// would need a server change). Lowered to 1.35x the same evening because defenders found monsters too tanky:
        /// balance_sim Easy waves, 2.5 s/rune drawer 0 % → 62 % wins (1.8 s drawer 100 %); attacker vs bot unchanged
        /// (1.2x would have made the Hard bot win most duels). Hard waves stay 0 % for every profile.
        /// </summary>
        public const float MonsterHpScale = 1.35f;
        public static float MonsterHp(int tier, int wave, bool duel, Modifiers mod) => Monsters[tier].Hp * MonsterHpScale * mod.Hp * (duel ? MonsterHpBoost : 1f);
        /// <summary>Speed in field heights per second. Tuned 08/12/2026: no per-wave growth (reference +5.5 %/wave).</summary>
        public static float MonsterSpeed(int tier, int wave, bool duel, Modifiers mod) => Monsters[tier].SpeedPx * mod.Speed / ReferenceHeight;
        public static float GateDamage(bool duel, int tier) => duel ? 8 + tier * 2 : 12;
        public static float GateDamage(bool duel, int tier, bool boss) => boss ? BossGateDamage : GateDamage(duel, tier);
        public static int KillScore(int wave) => 20 + wave * 5;

        /// <summary>Reference complexity: path length over bounding diagonal, sharp turns and stroke count, clamped to [0,1].</summary>
        public static float Complexity(IReadOnlyList<IReadOnlyList<Vec2>> strokes)
        {
            if (strokes == null || strokes.Count == 0) return 0;
            double length = 0; var turns = 0;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            var any = false;
            foreach (var stroke in strokes)
            {
                for (var i = 0; i < stroke.Count; i++)
                {
                    var p = stroke[i]; any = true;
                    minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X); minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
                    if (i > 0) length += Hypot(p.X - stroke[i - 1].X, p.Y - stroke[i - 1].Y);
                }
                for (var i = 2; i < stroke.Count; i += 3)
                {
                    Vec2 a = stroke[i - 2], b = stroke[i - 1], c = stroke[i];
                    double ax = b.X - a.X, ay = b.Y - a.Y, bx = c.X - b.X, by = c.Y - b.Y;
                    var cross = Math.Abs(ax * by - ay * bx);
                    var den = Hypot(ax, ay) * Hypot(bx, by);
                    if (den > 0 && cross / den > 0.32) turns++;
                }
            }
            if (!any) return 0;
            var diag = Hypot(maxX - minX, maxY - minY);
            if (diag == 0) diag = 1;
            var ratio = length / diag;
            return (float)Math.Min(1, Math.Max(0, (ratio - 1) * 0.19 + turns * 0.035 + (strokes.Count - 1) * 0.065));
        }

        /// <summary>
        /// round(22 + 30c + 36·bonus); reference was round(14 + 30c + 18·bonus), raised 08/12/2026 after phone
        /// play so recognized runes matter more than raw complexity. The k-NN vote quality is replaced by the
        /// CNN softmax probability, and only labels at or above the 0.7 threshold count as recognized.
        /// </summary>
        public static int Damage(float complexity, int runeIndex, float probability)
        {
            var bonus = 0f;
            if (IsRecognized(runeIndex, probability, complexity))
                bonus = Math.Min(1.5f, Runes[runeIndex].Level * 0.22f) * Math.Min(1f, probability);
            return (int)Math.Round(22 + 30 * complexity + 36 * bonus, MidpointRounding.AwayFromZero);
        }

        public static bool IsRecognized(int runeIndex, float probability) =>
            runeIndex >= 0 && runeIndex < Runes.Length && probability >= RecognitionThreshold;

        /// <summary>Recognized and drawn as a shape, not a straight swipe (see <see cref="MinRuneComplexity"/>).</summary>
        public static bool IsRecognized(int runeIndex, float probability, float complexity) =>
            IsRecognized(runeIndex, probability) && complexity >= MinRuneComplexity;

        /// <summary>Limits of a shot message accepted by the room server.</summary>
        public const int MaxShotStrokes = 8, MaxShotStrokePoints = 512, MaxShotPoints = 2048;

        /// <summary>
        /// A normalized shape trimmed to the server's shot limits: at most 8 strokes, each with 2-512 points and
        /// 2048 in total, coordinates in [-0.5, 0.5]. Long strokes are evenly subsampled, keeping both ends.
        /// </summary>
        public static Vec2[][] ShotShape(Vec2[][] shape)
        {
            var strokes = new List<Vec2[]>();
            if (shape != null)
                foreach (var stroke in shape)
                    if (stroke != null && stroke.Length > 0 && strokes.Count < MaxShotStrokes) strokes.Add(stroke);
            if (strokes.Count == 0) return new[] { new[] { new Vec2(-0.25f, 0), new Vec2(0.25f, 0) } };
            var budget = Math.Min(MaxShotStrokePoints, MaxShotPoints / strokes.Count);
            var result = new Vec2[strokes.Count][];
            for (var s = 0; s < strokes.Count; s++)
            {
                var src = strokes[s];
                if (src.Length == 1) src = new[] { src[0], src[0] };
                var n = Math.Min(budget, src.Length);
                var dst = new Vec2[n];
                for (var i = 0; i < n; i++)
                {
                    var p = src[n == src.Length ? i : (int)Math.Round(i * (src.Length - 1) / (double)(n - 1))];
                    dst[i] = new Vec2(Math.Max(-0.5f, Math.Min(0.5f, p.X)), Math.Max(-0.5f, Math.Min(0.5f, p.Y)));
                }
                result[s] = dst;
            }
            return result;
        }

        /// <summary>Center strokes and scale the larger side to 1, as the reference projectile shape.</summary>
        public static Vec2[][] NormalizeStrokes(IReadOnlyList<IReadOnlyList<Vec2>> strokes)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var s in strokes) foreach (var p in s)
            { minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X); minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y); }
            var size = Math.Max(Math.Max(maxX - minX, maxY - minY), 1f);
            float cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
            var result = new Vec2[strokes.Count][];
            for (var i = 0; i < strokes.Count; i++)
            {
                result[i] = new Vec2[strokes[i].Count];
                for (var j = 0; j < strokes[i].Count; j++) result[i][j] = new Vec2((strokes[i][j].X - cx) / size, (strokes[i][j].Y - cy) / size);
            }
            return result;
        }

        static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);

        static Vec2[] P(params float[] xy)
        {
            var result = new Vec2[xy.Length / 2];
            for (var i = 0; i < result.Length; i++) result[i] = new Vec2(xy[2 * i], xy[2 * i + 1]);
            return result;
        }

        static Vec2[] Circle()
        {
            var result = new Vec2[41];
            for (var i = 0; i < result.Length; i++)
            {
                var a = i / 40.0 * Math.PI * 2;
                result[i] = new Vec2(0.5f + 0.4f * (float)Math.Cos(a), 0.5f + 0.4f * (float)Math.Sin(a));
            }
            return result;
        }

        static Vec2[] Star()
        {
            var result = new Vec2[11];
            for (var i = 0; i < result.Length; i++)
            {
                var a = -Math.PI / 2 + (i % 10) * Math.PI * 4 / 5;
                result[i] = new Vec2(0.5f + (float)Math.Cos(a) * 0.43f, 0.5f + (float)Math.Sin(a) * 0.43f);
            }
            return result;
        }
    }
}
