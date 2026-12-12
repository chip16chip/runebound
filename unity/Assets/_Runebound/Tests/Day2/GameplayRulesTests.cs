using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Runebound.Gameplay;
using Unity.InferenceEngine;
using UnityEditor;

namespace Runebound.Tests
{
    public class GameplayRulesTests
    {
        static IReadOnlyList<IReadOnlyList<Vec2>> One(params Vec2[] points) => new[] { points };
        static Vec2[] Line(int n) => Enumerable.Range(0, n).Select(i => new Vec2(i * 10, 0)).ToArray();

        [Test]
        public void ReferenceTablesAreUnchanged()
        {
            Assert.That(GameRules.Monsters.Length, Is.EqualTo(10));
            Assert.That(GameRules.Monsters[0].Hp, Is.EqualTo(26)); Assert.That(GameRules.Monsters[9].Hp, Is.EqualTo(230));
            Assert.That(GameRules.Monsters[9].SpeedPx, Is.EqualTo(71));
            Assert.That(GameRules.Picks, Is.EqualTo(new[] { 0, 2, 3, 6, 9 }));
            Assert.That(GameRules.Runes.Select(r => r.Id), Is.EqualTo(new[] { "circle", "lightning", "star", "sword", "crown", "dragon" }));
            Assert.That(GameRules.Runes.Select(r => r.Level), Is.EqualTo(new[] { 2, 1, 3, 3, 4, 5 }));
        }

        [TestCase(0, 2)] [TestCase(2, 3)] [TestCase(3, 4)] [TestCase(6, 6)] [TestCase(9, 10)]
        public void SummonCostMatchesDuelBalance(int tier, int cost) => Assert.That(GameRules.Cost(tier), Is.EqualTo(cost));

        [Test]
        public void DuelBotAndSummonDepthMatchTunedBalance()
        {
            Assert.That(GameRules.BotDamageEasy, Is.EqualTo(47)); Assert.That(GameRules.BotIntervalEasy, Is.EqualTo(1.6f));
            Assert.That(GameRules.BotDamageHard, Is.EqualTo(72)); Assert.That(GameRules.BotIntervalHard, Is.EqualTo(0.85f));
            Assert.That(GameRules.MaxSummonYFor(0), Is.EqualTo(0.45f));
            Assert.That(GameRules.MaxSummonYFor(9), Is.EqualTo(0.225f).Within(1e-5f), "big monsters start further from the gate");
        }

        [Test]
        public void DifficultyModifiersMatchTunedBalance()
        {
            var easy = GameRules.Mod(false, Difficulty.Easy); var hard = GameRules.Mod(false, Difficulty.Hard); var duel = GameRules.Mod(true, Difficulty.Hard);
            Assert.That(new[] { easy.Hp, easy.Speed, easy.Gap }, Is.EqualTo(new[] { 0.7f, 0.7f, 1.2f }));
            Assert.That(new[] { hard.Hp, hard.Speed, hard.Gap }, Is.EqualTo(new[] { 1f, 0.8f, 0.9f }));
            Assert.That(hard.Count, Is.EqualTo(1.2f)); Assert.That(hard.VariedSpawns, Is.True);
            Assert.That(easy.Count, Is.EqualTo(1f)); Assert.That(easy.VariedSpawns, Is.False); Assert.That(duel.VariedSpawns, Is.False);
            Assert.That(new[] { duel.Hp, duel.Speed, duel.Gap }, Is.EqualTo(new[] { 1f, 1f, 1f }));
        }

        [Test]
        public void WaveScalingMatchesTunedBalance()
        {
            var mod = GameRules.Mod(false, Difficulty.Hard);
            Assert.That(GameRules.MonsterHp(3, 5, false, mod), Is.EqualTo(55f * 1.75f).Within(1e-4), "no per-wave HP growth, no duel HP boost in waves");
            Assert.That(GameRules.MonsterSpeed(3, 5, false, mod), Is.EqualTo(37 * 0.8f / 720f).Within(1e-6), "no per-wave speed growth");
            Assert.That(GameRules.MonsterHp(3, 5, true, GameRules.Mod(true, Difficulty.Easy)), Is.EqualTo(55 * 1.75f * 1.5f).Within(1e-4));
            Assert.That(GameRules.SpawnCount(1), Is.EqualTo(3)); Assert.That(GameRules.SpawnCount(10), Is.EqualTo(12));
            Assert.That(GameRules.SpawnGap(10, mod), Is.EqualTo(0.9f * 0.9f).Within(1e-5));
            Assert.That(GameRules.SpawnCount(10, mod), Is.EqualTo(14)); Assert.That(GameRules.SpawnCount(1, mod), Is.EqualTo(4));
            Assert.That(GameRules.SpawnCount(10, GameRules.Mod(false, Difficulty.Easy)), Is.EqualTo(12));
            Assert.That(GameRules.SpawnGap(20, GameRules.Mod(true, Difficulty.Easy)), Is.EqualTo(0.5f));
            Assert.That(GameRules.SpawnTier(1, 0.0), Is.EqualTo(0)); Assert.That(GameRules.SpawnTier(1, 0.99), Is.EqualTo(1));
            Assert.That(GameRules.SpawnTier(10, 0.0), Is.EqualTo(3)); Assert.That(GameRules.SpawnTier(10, 0.99), Is.EqualTo(5));
            Assert.That(GameRules.WaveHeal, Is.EqualTo(25f));
            Assert.That(GameRules.GateDamage(false, 9), Is.EqualTo(12)); Assert.That(GameRules.GateDamage(true, 9), Is.EqualTo(26));
            Assert.That(GameRules.KillScore(3), Is.EqualTo(35));
        }

        [Test]
        public void ComplexityOfStraightLineIsZeroAndGrowsWithStrokes()
        {
            Assert.That(GameRules.Complexity(One(Line(10))), Is.EqualTo(0));
            var star = GameRules.Runes[2].Template.Select(p => new Vec2(p.X * 300, p.Y * 300)).ToArray();
            var c1 = GameRules.Complexity(One(star));
            Assert.That(c1, Is.GreaterThan(0.5f).And.LessThanOrEqualTo(1f));
            var twoStrokes = new[] { Line(10), Line(10).Select(p => new Vec2(p.X, 50)).ToArray() };
            Assert.That(GameRules.Complexity(twoStrokes), Is.GreaterThan(GameRules.Complexity(One(Line(10)))));
        }

        [Test]
        public void DamageUsesTunedFormulaAndThreshold()
        {
            Assert.That(GameRules.Damage(0, -1, 0), Is.EqualTo(22));
            Assert.That(GameRules.Damage(1, -1, 0), Is.EqualTo(52));
            Assert.That(GameRules.Damage(0.5f, 5, 0.69f), Is.EqualTo(37), "below 0.7 is free drawing, no bonus");
            // dragon level 5 -> min(1.5, 1.1) * 0.9 = 0.99 -> 22 + 15 + 35.64
            Assert.That(GameRules.Damage(0.5f, 5, 0.9f), Is.EqualTo(73));
            Assert.That(GameRules.Damage(1, 5, 1f), Is.EqualTo(92));
        }

        [Test]
        public void StraightSwipeGetsNoRuneBonus()
        {
            var swipe = One(Line(7));
            var c = GameRules.Complexity(swipe);
            Assert.That(c, Is.LessThan(GameRules.MinRuneComplexity));
            Assert.That(GameRules.IsRecognized(3, 0.9f, c), Is.False, "a swipe the CNN calls Kiếm is still free drawing");
            Assert.That(GameRules.Damage(c, 3, 0.9f), Is.EqualTo(GameRules.Damage(c, -1, 0)));
            Assert.That(GameRules.IsRecognized(3, 0.9f, GameRules.MinRuneComplexity), Is.True);
            var s = Session(Role.Defender);
            for (var i = 0; i < 400 && s.Monsters.Count == 0; i++) s.Tick(0.05f);
            var result = s.Fire(swipe, 3, 0.9f);
            Assert.That(result.Status, Is.EqualTo(FireStatus.Fired));
            Assert.That(result.Recognized, Is.False);
        }

        [Test]
        public void NormalizedShapeIsCenteredWithUnitMaxSide()
        {
            var shape = GameRules.NormalizeStrokes(One(new Vec2(100, 100), new Vec2(300, 200)));
            Assert.That(shape[0][0].X, Is.EqualTo(-0.5f)); Assert.That(shape[0][1].X, Is.EqualTo(0.5f));
            Assert.That(shape[0][0].Y, Is.EqualTo(-0.25f)); Assert.That(shape[0][1].Y, Is.EqualTo(0.25f));
        }

        static GameSession Session(Role role, Difficulty difficulty = Difficulty.Easy, double r = 0.5) =>
            new GameSession(new GameConfig { Role = role, Difficulty = difficulty }, () => r);

        static void Run(GameSession s, float seconds) { for (var t = 0f; t < seconds && !s.Ended; t += 0.02f) s.Tick(0.02f); }

        [Test]
        public void DefenderWaveSpawnsThenMonstersHitGate()
        {
            var s = Session(Role.Defender);
            s.Tick(0.02f);
            Assert.That(s.Monsters.Count, Is.EqualTo(1), "first spawn is immediate");
            Assert.That(s.Monsters[0].Y, Is.EqualTo(GameRules.SpawnY).Within(0.01f));
            var hits = 0; s.GateHit += _ => hits++;
            Run(s, 60);
            Assert.That(hits, Is.GreaterThanOrEqualTo(3));
            Assert.That(s.Wave, Is.GreaterThanOrEqualTo(2), "wave clears when all spawned and none remain, even without kills");
        }

        [Test]
        public void UndefendedGateFallsAndDefenderLoses()
        {
            var s = Session(Role.Defender, Difficulty.Hard);
            Run(s, 600);
            Assert.That(s.Ended, Is.True); Assert.That(s.DefenderWon, Is.False); Assert.That(s.PlayerWon, Is.False);
            Assert.That(s.Hp, Is.LessThanOrEqualTo(0));
        }

        [Test]
        public void ShotsKillFrontMonsterAndScore()
        {
            var s = Session(Role.Defender);
            s.Tick(0.02f);
            var target = s.Monsters[0];
            var big = One(GameRules.Runes[5].Template.Select(p => new Vec2(p.X * 300, p.Y * 300)).ToArray());
            var killed = 0; s.MonsterKilled += _ => killed++;
            for (var i = 0; i < 4 && target.Alive; i++)
            {
                var result = s.Fire(big, 5, 0.95f);
                Assert.That(result.Status, Is.EqualTo(FireStatus.Fired));
                Assert.That(result.Recognized, Is.True);
                Run(s, GameRules.ProjectileLife + 0.05f);
            }
            Assert.That(killed, Is.EqualTo(1));
            Assert.That(s.Score, Is.EqualTo(GameRules.KillScore(1)));
            Assert.That(s.Remaining, Is.EqualTo(GameRules.SpawnCount(1) - 1));
        }

        [Test]
        public void HardEndsLastWavesWithSpacedBossRush()
        {
            var hard = GameRules.Mod(false, Difficulty.Hard); var easy = GameRules.Mod(false, Difficulty.Easy);
            Assert.That(new[] { 7, 8, 9, 10 }.Select(w => GameRules.BossCount(w, hard)), Is.EqualTo(new[] { 0, 2, 3, 4 }));
            Assert.That(GameRules.BossCount(10, easy), Is.EqualTo(0)); Assert.That(GameRules.BossCount(10, GameRules.Mod(true, Difficulty.Hard)), Is.EqualTo(0));
            Assert.That(GameRules.TotalSpawns(10, hard), Is.EqualTo(18)); Assert.That(GameRules.TotalSpawns(10, easy), Is.EqualTo(12));
            Assert.That(new[] { 0, 1, 2 }.Select(GameRules.BossTier), Is.EqualTo(new[] { 8, 9, 8 }));
            Assert.That(GameRules.GateDamage(false, 9, true), Is.EqualTo(GameRules.BossGateDamage)); Assert.That(GameRules.GateDamage(false, 9, false), Is.EqualTo(12));
            Assert.That(GameRules.VariedSpawnTier(1, 0.0), Is.EqualTo(0)); Assert.That(GameRules.VariedSpawnTier(1, 0.99), Is.EqualTo(2));
            Assert.That(GameRules.VariedSpawnTier(10, 0.0), Is.EqualTo(2)); Assert.That(GameRules.VariedSpawnTier(10, 0.99), Is.EqualTo(5));
        }

        [Test]
        public void VariedSpawnCoversTopNearAndBothSides()
        {
            var top = GameRules.VariedSpawn(0.1, 0.5, 1, 0.5);
            Assert.That(top.X, Is.EqualTo(0.5f).Within(1e-5)); Assert.That(top.Y, Is.EqualTo(GameRules.NearSpawnY).Within(1e-5));
            Assert.That(GameRules.VariedSpawn(0.1, 0.5, 0, 0.5).Y, Is.EqualTo(GameRules.SpawnY).Within(1e-5));
            var left = GameRules.VariedSpawn(0.6, 0, 0.5, 0); var right = GameRules.VariedSpawn(0.9, 0, 0.5, 1);
            Assert.That(left.X, Is.LessThan(0)); Assert.That(right.X, Is.GreaterThan(1));
            Assert.That(left.Y, Is.InRange(0.05f, 0.45f)); Assert.That(left.TargetX, Is.EqualTo(0.3f).Within(1e-5)); Assert.That(right.TargetX, Is.EqualTo(0.7f).Within(1e-5));
        }

        [Test]
        public void EasyKeepsFarEdgeStraightSpawnsAndHardWalksTowardGate()
        {
            var easy = Session(Role.Defender);
            easy.Tick(0.02f);
            Assert.That(easy.Monsters[0].Y, Is.EqualTo(GameRules.SpawnY).Within(0.01f));
            Assert.That(easy.Monsters[0].DirX, Is.EqualTo(0)); Assert.That(easy.Monsters[0].DirY, Is.EqualTo(1));

            var values = new Queue<double>(new[] { 0.0, 0.8, 0.0, 0.5, 0.0, 0.0 }); // tier, side=right, along, depth, target=0.3, wiggle
            var hard = new GameSession(new GameConfig { Role = Role.Defender, Difficulty = Difficulty.Hard }, () => values.Count > 0 ? values.Dequeue() : 0.0);
            hard.Tick(0.02f);
            var m = hard.Monsters[0];
            Assert.That(m.X, Is.GreaterThan(1)); Assert.That(m.DirX, Is.LessThan(0)); Assert.That(m.DirY, Is.GreaterThan(0));
            Assert.That(m.DirX * m.DirX + m.DirY * m.DirY, Is.EqualTo(1).Within(1e-4));
            Assert.That(hard.Remaining, Is.EqualTo(GameRules.SpawnCount(1, hard.Mod)));
        }

        [Test]
        public void FireRejectsShortDrawingAndEmptyField()
        {
            var s = Session(Role.Defender);
            Assert.That(s.Fire(One(Line(4)), -1, 0).Status, Is.EqualTo(FireStatus.TooShort));
            Assert.That(s.Fire(One(Line(6)), -1, 0).Status, Is.EqualTo(FireStatus.NoTarget));
            Assert.That(Session(Role.Attacker).Fire(One(Line(6)), -1, 0).Status, Is.EqualTo(FireStatus.NotAllowed));
        }

        [Test]
        public void ClearingTenWavesWins()
        {
            var s = Session(Role.Defender);
            var line = One(GameRules.Runes[2].Template.Select(p => new Vec2(p.X * 300, p.Y * 300)).ToArray());
            for (var step = 0; step < 200000 && !s.Ended; step++)
            {
                s.Tick(0.02f);
                if (step % 5 == 0 && s.Monsters.Count > 0) s.Fire(line, 2, 1f);
            }
            Assert.That(s.Ended, Is.True); Assert.That(s.DefenderWon, Is.True); Assert.That(s.Wave, Is.EqualTo(10));
        }

        [Test]
        public void AttackerSpendsEnergyAndBotDefends()
        {
            var s = Session(Role.Attacker);
            Assert.That(s.Energy, Is.EqualTo(10));
            Assert.That(s.Summon(1, 0.5f, 0.2f), Is.False, "tier 1 is not a pick");
            Assert.That(s.Summon(9, 0.5f, 0.9f), Is.True);
            Assert.That(s.Energy, Is.EqualTo(0));
            Assert.That(s.Monsters[0].Y, Is.EqualTo(GameRules.MaxSummonYFor(9)).Within(1e-5f), "tier 9 is clamped further back");
            Assert.That(s.Summon(0, 0.5f, 0.1f), Is.False, "not enough energy");
            Run(s, 2.6f);
            Assert.That(s.Energy, Is.GreaterThan(2.5f));
            Assert.That(s.Monsters.Any(m => m.Tier == 9 && m.Hp < m.MaxHp), Is.True, "bot shoots the front monster after 2 s");
            Assert.That(s.Summon(0, 0.5f, 0.9f), Is.True);
            Assert.That(s.Monsters.Last().Y, Is.EqualTo(0.45f), "tier 0 may still be summoned down to 45%");
        }

        [Test]
        public void DuelTimeoutGivesDefenderTheWin()
        {
            var s = Session(Role.Attacker);
            Run(s, 125);
            Assert.That(s.Ended, Is.True); Assert.That(s.DefenderWon, Is.True); Assert.That(s.PlayerWon, Is.False);
        }

        [Test]
        public void PausedSessionDoesNotAdvance()
        {
            var s = Session(Role.Defender);
            s.Paused = true; s.Tick(0.02f);
            Assert.That(s.Monsters.Count, Is.EqualTo(0));
        }

        [Test]
        public void RasterizerMatchesQuickDrawLayout()
        {
            var image = StrokeRasterizer.Rasterize(One(GameRules.Runes[0].Template.Select(p => new Vec2(p.X * 500, p.Y * 500)).ToArray()));
            Assert.That(image.Length, Is.EqualTo(784));
            var lit = image.Count(v => v > 0) / 784f;
            Assert.That(lit, Is.InRange(0.15f, 0.4f));
            Assert.That(image.Max(), Is.EqualTo(1f));
            Assert.That(image[14 * 28 + 14], Is.EqualTo(0), "circle center stays empty");
            for (var i = 0; i < 28; i++) { Assert.That(image[i], Is.EqualTo(0)); Assert.That(image[27 * 28 + i], Is.EqualTo(0)); }
        }

        [Test]
        public void SeparateStrokesAreNotJoined()
        {
            var image = StrokeRasterizer.Rasterize(new[] { new[] { new Vec2(0, 0), new Vec2(0, 100) }, new[] { new Vec2(100, 0), new Vec2(100, 100) } });
            Assert.That(image[14 * 28 + 14], Is.EqualTo(0));
        }

        [Test]
        public void RasterizedTemplatesAreRecognizedByRealModel()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ModelAsset>("Assets/_Runebound/Models/runes.onnx");
            Assert.That(asset, Is.Not.Null);
            using var worker = new Worker(ModelLoader.Load(asset), BackendType.CPU);
            for (var label = 0; label < 6; label++)
            {
                var strokes = One(GameRules.Runes[label].Template.Select(p => new Vec2(p.X * 400, p.Y * 400)).ToArray());
                using var input = new Tensor<float>(new TensorShape(1, 1, 28, 28), StrokeRasterizer.Rasterize(strokes));
                worker.Schedule(input);
                using var output = (worker.PeekOutput() as Tensor<float>).ReadbackAndClone();
                var logits = output.DownloadToArray();
                var max = logits.Max();
                var exp = logits.Select(v => Math.Exp(v - max)).ToArray();
                var best = Array.IndexOf(logits, max);
                var probability = exp[best] / exp.Sum();
                UnityEngine.Debug.Log($"[Runebound.Day2] template={GameRules.Runes[label].Id} prediction={GameRules.Runes[best].Id} probability={probability:F4}");
                Assert.That(best, Is.EqualTo(label), GameRules.Runes[label].Id);
                Assert.That(probability, Is.GreaterThanOrEqualTo(GameRules.RecognitionThreshold), GameRules.Runes[label].Id);
            }
        }
    }
}
