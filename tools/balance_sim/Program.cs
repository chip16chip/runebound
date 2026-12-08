// Headless balance simulation for the Day 2 offline rules (GameRules/GameSession, no Unity).
// Run: dotnet run -c Release --project tools/balance_sim [-- runs]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Runebound.Gameplay;

static class Program
{
    const float Dt = 1f / 60f;
    const float TimeCap = 1800f;

    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        if (args.Length > 0 && args[0] == "waves") { HardWaves(args.Length > 1 ? int.Parse(args[1]) : 200); return 0; }
        if (args.Length > 0 && args[0] == "trace") { TraceDuel(args[1] == "hard" ? Difficulty.Hard : Difficulty.Easy, int.Parse(args[2])); return 0; }
        if (args.Length > 0 && args[0] == "duel") { DuelSweep(args.Length > 1 ? int.Parse(args[1]) : 200); return 0; }
        if (args.Length > 0 && args[0] == "quick") { Quick(args.Length > 1 ? int.Parse(args[1]) : 200); return 0; }
        var runs = args.Length > 0 ? int.Parse(args[0]) : 300;

        foreach (var profile in Profiles) { Input = profile; DamageTable(); }
        Input = Profiles[1];
        Console.WriteLine($"Các mục sau dùng hồ sơ: {Input.Name}\n");
        WavePressure();
        DefenderSweep(runs);
        DefenderWaveDetail(runs);
        DuelSweep(runs);
        return 0;
    }

    // ---------- Simulated finger strokes ----------

    /// <summary>How the phone samples a finger stroke. MatchController keeps a point only when it moved more than 3 px.</summary>
    sealed class InputProfile
    {
        public string Name; public float SizePx, SpacingPx, JitterPx;
    }

    static readonly InputProfile[] Profiles =
    {
        new InputProfile { Name = "Vẽ nhanh: hình 500 px, điểm cách 12 px, rung 0.8 px", SizePx = 500, SpacingPx = 12, JitterPx = .8f },
        new InputProfile { Name = "Vẽ thường: hình 500 px, điểm cách 8 px, rung 1 px", SizePx = 500, SpacingPx = 8, JitterPx = 1f },
        new InputProfile { Name = "Vẽ chậm: hình 400 px, điểm cách 4 px, rung 1.5 px", SizePx = 400, SpacingPx = 4, JitterPx = 1.5f },
    };

    static InputProfile Input = Profiles[1];

    /// <summary>Template resampled at the profile spacing with Gaussian finger jitter.</summary>
    static List<IReadOnlyList<Vec2>> Strokes(RuneKind rune, Random rng)
    {
        float scale = Input.SizePx, step = Input.SpacingPx / Input.SizePx, jitter = Input.JitterPx;
        var t = rune.Template;
        var pts = new List<Vec2> { Jit(t[0]) };
        for (var i = 1; i < t.Length; i++)
        {
            float dx = t[i].X - t[i - 1].X, dy = t[i].Y - t[i - 1].Y;
            var n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / step));
            for (var k = 1; k <= n; k++) pts.Add(Jit(new Vec2(t[i - 1].X + dx * k / n, t[i - 1].Y + dy * k / n)));
        }
        return new List<IReadOnlyList<Vec2>> { pts };

        Vec2 Jit(Vec2 p) => new Vec2(p.X * scale + Gauss(rng) * jitter, p.Y * scale + Gauss(rng) * jitter);
    }

    /// <summary>An unrecognized scribble: random smooth-ish zigzag of 4–8 segments.</summary>
    static List<IReadOnlyList<Vec2>> Scribble(Random rng)
    {
        var corners = Enumerable.Range(0, 4 + rng.Next(5)).Select(_ => new Vec2((float)rng.NextDouble(), (float)rng.NextDouble())).ToArray();
        return Strokes(new RuneKind("free", "free", 0, corners), rng);
    }

    static float Gauss(Random rng) => (float)(Math.Sqrt(-2 * Math.Log(1 - rng.NextDouble())) * Math.Cos(2 * Math.PI * rng.NextDouble()));

    // ---------- Quick tuning view (calibrated to the 08/12 phone sessions) ----------

    /// <summary>Phone logs: complexity 0.3–0.7 per rune (fast profile), ~2.2–3 s per shot, 58–72 % recognized.</summary>
    static Player[] QuickPlayers => new[]
    {
        new Player { Name = "Bạn (phiên 08/12 13:00): 1.1s/hình, nhận 93%", DrawSeconds = 1.1f, RecognizeRate = .93f, Runes = AllRunes },
        new Player { Name = "Rất nhanh (như phiên 08/12 12:18): 1.2s/hình, nhận 83%", DrawSeconds = 1.2f, RecognizeRate = .83f, Runes = AllRunes },
        new Player { Name = "Giỏi: 1.8s/hình, nhận 90%", DrawSeconds = 1.8f, RecognizeRate = .9f, Runes = AllRunes },
        new Player { Name = "Trung bình: 2.5s/hình, nhận 75%", DrawSeconds = 2.5f, RecognizeRate = .75f, Runes = AllRunes },
        new Player { Name = "Mới chơi: 3.5s/hình, nhận 60%", DrawSeconds = 3.5f, RecognizeRate = .6f, Runes = AllRunes },
    };

    static void Quick(int runs)
    {
        Input = Profiles[0];
        DamageTable();
        Console.WriteLine($"| Người chơi | Dễ thắng % | Dễ màn TB | Khó thắng % | Khó màn TB | Khó HP cuối (thắng) |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var pl in QuickPlayers)
        {
            var e = Enumerable.Range(0, runs).Select(s => PlayDefender(Difficulty.Easy, pl, 7000 + s)).ToList();
            var h = Enumerable.Range(0, runs).Select(s => PlayDefender(Difficulty.Hard, pl, 7000 + s)).ToList();
            string HpWin(List<DefenderResult> l) => l.Any(r => r.Won) ? l.Where(r => r.Won).Average(r => r.Hp).ToString("0") : "–";
            Console.WriteLine($"| {pl.Name} | {100.0 * e.Count(r => r.Won) / runs:0} | {e.Average(r => r.Won ? 11 : r.Wave):0.0} | {100.0 * h.Count(r => r.Won) / runs:0} | {h.Average(r => r.Won ? 11 : r.Wave):0.0} | {HpWin(h)} |");
        }
        Console.WriteLine("\n(Màn TB: 11 = thắng cả 10 màn)");
    }

    /// <summary>Per-wave survival and gate hits on Hard for the quick players.</summary>
    static void HardWaves(int runs)
    {
        Input = Profiles[0];
        Console.WriteLine("| Màn | " + string.Join(" | ", QuickPlayers.Take(3).Select(p => p.Name.Split(':')[0] + ": còn sống % / trúng TB")) + " |");
        Console.WriteLine("| --- | --- | --- | --- |");
        var all = QuickPlayers.Take(3).Select(pl => Enumerable.Range(0, runs).Select(s => PlayDefender(Difficulty.Hard, pl, 7000 + s)).ToList()).ToList();
        for (var w = 1; w <= GameRules.Waves; w++)
            Console.WriteLine($"| {w} | " + string.Join(" | ", all.Select(l =>
            {
                var a = l.Where(r => r.Won || r.Wave >= w).ToList();
                return $"{100.0 * a.Count / l.Count:0} / {(a.Count == 0 ? 0 : a.Average(r => r.HitsInWave[w])):0.0}";
            })) + " |");
    }

    // ---------- 1. Damage per rune ----------

    static void DamageTable()
    {
        Console.WriteLine($"## 1. Sát thương mỗi phát — {Input.Name} (200 mẫu)\n");
        Console.WriteLine("| Hình | Level | Complexity TB | Sát thương p=1.0 | p=0.85 | p=0.70 | Không nhận diện (p<0.7) |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- | --- |");
        var rng = new Random(1);
        for (var r = 0; r < GameRules.Runes.Length; r++)
        {
            var rune = GameRules.Runes[r];
            var cs = Enumerable.Range(0, 200).Select(_ => GameRules.Complexity(Strokes(rune, rng))).ToArray();
            var c = cs.Average();
            Console.WriteLine($"| {rune.Name} | {rune.Level} | {c:0.00} | {Avg(cs, r, 1f):0.0} | {Avg(cs, r, .85f):0.0} | {Avg(cs, r, .7f):0.0} | {Avg(cs, -1, 0):0.0} |");
        }
        var sc = Enumerable.Range(0, 200).Select(_ => GameRules.Complexity(Scribble(rng))).ToArray();
        Console.WriteLine($"| Nguệch ngoạc | – | {sc.Average():0.00} | – | – | – | {Avg(sc, -1, 0):0.0} |");
        Console.WriteLine();

        static double Avg(float[] cs, int rune, float p) => cs.Average(c => GameRules.Damage(c, rune, p));
    }

    // ---------- 2. Static wave pressure ----------

    static void WavePressure()
    {
        Console.WriteLine("## 2. Áp lực từng màn (giá trị kỳ vọng, chế độ phòng thủ)\n");
        Console.WriteLine("| Màn | Số quái | Tier TB | HP/quái TB Dễ | Khó | Tổng HP Dễ | Khó | Thời gian đi tới cổng (s) Dễ | Khó | Giãn cách sinh (s) Dễ | Khó |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
        var easy = GameRules.Mod(false, Difficulty.Easy);
        var hard = GameRules.Mod(false, Difficulty.Hard);
        for (var w = 1; w <= GameRules.Waves; w++)
        {
            // Expected over random01 ~ U(0,1): sample finely.
            var tiers = Enumerable.Range(0, 1000).Select(i => GameRules.SpawnTier(w, (i + 0.5) / 1000)).ToArray();
            double Hp(Modifiers m) => tiers.Average(t => GameRules.MonsterHp(t, w, false, m));
            double Travel(Modifiers m) => tiers.Average(t => (GameRules.GateY - GameRules.SpawnY) / GameRules.MonsterSpeed(t, w, false, m));
            var n = GameRules.SpawnCount(w);
            Console.WriteLine($"| {w} | {n} | {tiers.Average():0.0} | {Hp(easy):0} | {Hp(hard):0} | {Hp(easy) * n:0} | {Hp(hard) * n:0} | {Travel(easy):0.0} | {Travel(hard):0.0} | {GameRules.SpawnGap(w, easy):0.00} | {GameRules.SpawnGap(w, hard):0.00} |");
        }
        Console.WriteLine();
    }

    // ---------- 3. Defender (offline player draws) ----------

    sealed class Player
    {
        public string Name;
        public float DrawSeconds;     // time to draw one shape and press Bắn
        public float RecognizeRate;   // chance the CNN gives ≥ 0.7 on the intended rune
        public int[] Runes;           // runes the player cycles through at random
    }

    sealed class DefenderResult
    {
        public bool Won; public int Wave; public float Hp; public int GateHits; public float Seconds;
        public int[] HitsInWave = new int[GameRules.Waves + 1];
    }

    static DefenderResult PlayDefender(Difficulty diff, Player pl, int seed)
    {
        var rng = new Random(seed);
        var game = new GameSession(new GameConfig { Role = Role.Defender, Difficulty = diff }, rng.NextDouble);
        var res = new DefenderResult();
        game.GateHit += _ => { res.GateHits++; res.HitsInWave[game.Wave]++; };
        var drawLeft = pl.DrawSeconds * (0.8f + 0.4f * (float)rng.NextDouble());
        float t = 0;
        while (!game.Ended && t < TimeCap)
        {
            game.Tick(Dt); t += Dt;
            drawLeft -= Dt;
            if (drawLeft > 0 || game.Ended) continue;
            var rune = pl.Runes[rng.Next(pl.Runes.Length)];
            var strokes = Strokes(GameRules.Runes[rune], rng);
            var ok = rng.NextDouble() < pl.RecognizeRate;
            var p = ok ? 0.75f + 0.25f * (float)rng.NextDouble() : 0.3f + 0.39f * (float)rng.NextDouble();
            var r = game.Fire(strokes, rune, p);
            if (r.Status == FireStatus.NoTarget) { drawLeft = 0; continue; } // hold the drawing until a target appears
            drawLeft = pl.DrawSeconds * (0.8f + 0.4f * (float)rng.NextDouble());
        }
        res.Won = game.Ended && game.PlayerWon; res.Wave = game.Wave; res.Hp = game.Hp; res.Seconds = t;
        return res;
    }

    static readonly int[] AllRunes = { 0, 1, 2, 3, 4, 5 };

    static IEnumerable<Player> Players()
    {
        foreach (var draw in new[] { 1.5f, 2f, 2.5f, 3f, 4f })
        {
            yield return new Player { Name = $"Trộn 6 hình, vẽ {draw:0.0}s, nhận 85%", DrawSeconds = draw, RecognizeRate = .85f, Runes = AllRunes };
        }
        yield return new Player { Name = "Chỉ Ngôi sao, vẽ 2.0s, nhận 95%", DrawSeconds = 2f, RecognizeRate = .95f, Runes = new[] { 2 } };
        yield return new Player { Name = "Chỉ Tia chớp, vẽ 1.5s, nhận 95%", DrawSeconds = 1.5f, RecognizeRate = .95f, Runes = new[] { 1 } };
        yield return new Player { Name = "Trộn 6 hình, vẽ 2.5s, nhận 50%", DrawSeconds = 2.5f, RecognizeRate = .5f, Runes = AllRunes };
    }

    static void DefenderSweep(int runs)
    {
        Console.WriteLine($"## 3. Chế độ phòng thủ: người chơi giả ({runs} trận mỗi dòng)\n");
        Console.WriteLine("| Người chơi | Độ khó | Thắng % | Màn TB khi kết thúc | Màn thua sớm nhất (P10) | HP cổng cuối TB (trận thắng) | Lần cổng bị trúng TB | Thời lượng TB (phút) |");
        Console.WriteLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var pl in Players())
            foreach (var diff in new[] { Difficulty.Easy, Difficulty.Hard })
            {
                var rs = Enumerable.Range(0, runs).Select(s => PlayDefender(diff, pl, 1000 + s)).ToList();
                var wins = rs.Where(r => r.Won).ToList();
                var waves = rs.Select(r => r.Won ? 11 : r.Wave).OrderBy(w => w).ToList();
                var p10 = waves[(int)(waves.Count * 0.1)];
                Console.WriteLine($"| {pl.Name} | {(diff == Difficulty.Easy ? "Dễ" : "Khó")} | {100.0 * wins.Count / runs:0} | {rs.Average(r => r.Wave):0.0} | {(p10 > 10 ? "thắng" : p10.ToString())} | {(wins.Count > 0 ? wins.Average(r => r.Hp).ToString("0") : "–")} | {rs.Average(r => r.GateHits):0.0} | {rs.Average(r => r.Seconds) / 60:0.0} |");
            }
        Console.WriteLine();
    }

    static void DefenderWaveDetail(int runs)
    {
        Console.WriteLine($"## 4. Diễn biến từng màn — trộn 6 hình, vẽ 2.5s, nhận 85% ({runs} trận)\n");
        var pl = Players().First(p => p.DrawSeconds == 2.5f && p.RecognizeRate == .85f);
        Console.WriteLine("| Màn | Dễ: % trận còn sống khi vào màn | Dễ: cổng bị trúng TB trong màn | Khó: % còn sống | Khó: cổng bị trúng TB |");
        Console.WriteLine("| --- | --- | --- | --- | --- |");
        var e = Enumerable.Range(0, runs).Select(s => PlayDefender(Difficulty.Easy, pl, 5000 + s)).ToList();
        var h = Enumerable.Range(0, runs).Select(s => PlayDefender(Difficulty.Hard, pl, 5000 + s)).ToList();
        for (var w = 1; w <= GameRules.Waves; w++)
        {
            double Alive(List<DefenderResult> l) => 100.0 * l.Count(r => r.Won || r.Wave >= w) / l.Count;
            double Hits(List<DefenderResult> l) { var a = l.Where(r => r.Won || r.Wave >= w).ToList(); return a.Count == 0 ? 0 : a.Average(r => r.HitsInWave[w]); }
            Console.WriteLine($"| {w} | {Alive(e):0} | {Hits(e):0.0} | {Alive(h):0} | {Hits(h):0.0} |");
        }
        Console.WriteLine($"| Thắng | {100.0 * e.Count(r => r.Won) / runs:0} | | {100.0 * h.Count(r => r.Won) / runs:0} | |\n");
    }

    // ---------- 5. Duel (player summons, bot defends) ----------

    static (bool attackerWon, float hp, int summoned) PlayDuel(Difficulty diff, Func<GameSession, Random, int> pick, float tapDelay, int seed)
    {
        var rng = new Random(seed);
        var game = new GameSession(new GameConfig { Role = Role.Attacker, Difficulty = diff }, rng.NextDouble);
        float wait = tapDelay, t = 0; var n = 0;
        while (!game.Ended && t < GameRules.DuelSeconds + 5)
        {
            game.Tick(Dt); t += Dt; wait -= Dt;
            if (wait > 0 || game.Ended) continue;
            var tier = pick(game, rng);
            if (tier >= 0 && game.Summon(tier, 0.1f + 0.8f * (float)rng.NextDouble(), GameRules.MaxSummonYFor(tier) * (0.7f + 0.3f * (float)rng.NextDouble()))) { n++; wait = tapDelay; }
        }
        return (game.Ended && game.PlayerWon, game.Hp, n);
    }

    static void TraceDuel(Difficulty diff, int tier)
    {
        var rng = new Random(1);
        var g = new GameSession(new GameConfig { Role = Role.Attacker, Difficulty = diff }, rng.NextDouble);
        int kills = 0, leaks = 0; g.MonsterKilled += _ => kills++; g.GateHit += _ => leaks++;
        float t = 0, wait = 0, next = 0;
        while (!g.Ended && t < 125)
        {
            g.Tick(Dt); t += Dt; wait -= Dt;
            if (wait <= 0 && g.Summon(tier, 0.5f, GameRules.MaxSummonYFor(tier))) wait = 0.4f;
            if (t >= next) { Console.WriteLine($"t={t,5:0} alive={g.Monsters.Count(m => m.Alive),3} kills={kills,3} leaks={leaks,3} hp={g.Hp,5:0} energy={g.Energy:0.0}"); next += 10; }
        }
        Console.WriteLine($"end t={t:0} won(attacker)={g.PlayerWon} kills={kills} leaks={leaks}");
    }

    static readonly Dictionary<GameSession, int> Plan = new Dictionary<GameSession, int>();

    static void DuelSweep(int runs)
    {
        Console.WriteLine($"## 5. Đấu với bot (người chơi thả quái, {runs} trận mỗi dòng, chạm cách nhau ≥ 0.4 s)\n");
        var strategies = new (string name, Func<GameSession, Random, int> pick)[]
        {
            ("Spam tier 0", (g, r) => g.Energy >= GameRules.Cost(0) ? 0 : -1),
            ("Spam tier 2/3", (g, r) => { var t = r.Next(2) == 0 ? 2 : 3; return g.Energy >= GameRules.Cost(t) ? t : -1; }),
            ("Dồn tier 6", (g, r) => g.Energy >= GameRules.Cost(6) ? 6 : -1),
            ("Dồn tier 9", (g, r) => g.Energy >= GameRules.Cost(9) ? 9 : -1),
            ("Tier 9 dẫn đầu + bầy tier 0", (g, r) => g.Monsters.Any(m => m.Alive && m.Tier == 9) ? (g.Energy >= GameRules.Cost(0) ? 0 : -1) : (g.Energy >= GameRules.Cost(9) ? 9 : -1)),
            ("Đầy NL rồi xả bầy tier 0", (g, r) => { if (!Plan.ContainsKey(g)) { if (g.Energy < GameRules.MaxEnergy - 0.01f) return -1; Plan[g] = 1; } if (g.Energy >= GameRules.Cost(0)) return 0; Plan.Remove(g); return -1; }),
            ("Đầy NL rồi xả tier 2/3", (g, r) => { if (!Plan.ContainsKey(g)) { if (g.Energy < GameRules.MaxEnergy - 0.01f) return -1; Plan[g] = 1; } var t = r.Next(2) == 0 ? 2 : 3; if (g.Energy >= GameRules.Cost(t)) return t; Plan.Remove(g); return -1; }),
            ("Tier 6 dẫn đầu + bầy tier 0", (g, r) => g.Monsters.Any(m => m.Alive && m.Tier == 6) ? (g.Energy >= GameRules.Cost(0) ? 0 : -1) : (g.Energy >= GameRules.Cost(6) ? 6 : -1)),
            ("Ngẫu nhiên (chọn rồi để dành NL)", (g, r) => { if (!Plan.TryGetValue(g, out var t)) Plan[g] = t = GameRules.Picks[r.Next(GameRules.Picks.Length)]; if (g.Energy < GameRules.Cost(t)) return -1; Plan.Remove(g); return t; }),
        };
        Console.WriteLine("| Chiến thuật | Độ khó bot | Người chơi thắng % | HP cổng bot cuối TB | Quái thả TB |");
        Console.WriteLine("| --- | --- | --- | --- | --- |");
        foreach (var (name, pick) in strategies)
            foreach (var diff in new[] { Difficulty.Easy, Difficulty.Hard })
            {
                var rs = Enumerable.Range(0, runs).Select(s => PlayDuel(diff, pick, 0.4f, 9000 + s)).ToList();
                Console.WriteLine($"| {name} | {(diff == Difficulty.Easy ? "Dễ" : "Khó")} | {100.0 * rs.Count(r => r.attackerWon) / runs:0} | {rs.Average(r => Math.Max(0, r.hp)):0} | {rs.Average(r => r.summoned):0.0} |");
            }
        Console.WriteLine($"\nGhi chú: chế độ đấu, mỗi quái lọt cổng trừ 8 + 2·tier HP; giá quái {string.Join(", ", GameRules.Picks.Select(GameRules.Cost))} NL; bot bắn {GameRules.BotDamageEasy} dmg/{GameRules.BotIntervalEasy} s (Dễ) hoặc {GameRules.BotDamageHard} dmg/{GameRules.BotIntervalHard} s (Khó), chỉ nhắm quái đã qua y = 0.12.");
    }
}
