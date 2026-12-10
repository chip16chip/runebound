using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Runebound.Gameplay;

namespace Runebound.Tests
{
    /// <summary>Day 3: multiplayer rules of GameSession (defender authoritative, attacker mirror).</summary>
    public class MultiplayerRulesTests
    {
        static GameSession Remote(Role role) => new GameSession(new GameConfig { Role = role, Remote = true }, () => 0.5);
        static void Run(GameSession s, float seconds) { for (var t = 0f; t < seconds; t += 0.05f) s.Tick(0.05f); }

        [Test]
        public void RemoteDefenderHasNoBotAndOnlyRemoteSpawns()
        {
            var s = Remote(Role.Defender);
            Assert.That(s.Config.Duel, Is.True); Assert.That(s.Config.Mirror, Is.False);
            Run(s, 3f);
            Assert.That(s.Monsters, Is.Empty, "no waves in multiplayer");
            Assert.That(s.RemoteSpawn(1, 0.5f, 0.1f), Is.False, "tier 1 is not a pick");
            Assert.That(s.RemoteSpawn(9, 0.5f, 0.45f), Is.True);
            Assert.That(s.Monsters[0].Y, Is.EqualTo(GameRules.MaxSummonYFor(9)).Within(1e-5f), "same summon depth as the server");
            Assert.That(s.Summon(0, 0.5f, 0.1f), Is.False, "the defender cannot summon");
            Run(s, 2f);
            Assert.That(s.Monsters[0].Hp, Is.EqualTo(s.Monsters[0].MaxHp), "no bot shoots in multiplayer");
        }

        [Test]
        public void RemoteDefenderWinsOnTimeAndLosesOnGate()
        {
            var win = Remote(Role.Defender);
            Run(win, GameRules.DuelSeconds + 0.5f);
            Assert.That(win.Ended && win.DefenderWon, Is.True);

            var lose = Remote(Role.Defender);
            for (var i = 0; i < 5; i++) lose.RemoteSpawn(9, 0.2f + i * 0.1f, 0.2f);
            Run(lose, 10f);
            Assert.That(lose.Ended, Is.True); Assert.That(lose.DefenderWon, Is.False);
            Assert.That(lose.Hp, Is.LessThanOrEqualTo(0));
        }

        [Test]
        public void RemoteStateStaysInsideServerLimits()
        {
            var s = Remote(Role.Defender);
            s.RemoteSpawn(0, 0f, 0f); s.RemoteSpawn(9, 1f, 0.2f);
            Run(s, 1f);
            var state = s.RemoteMonsters();
            Assert.That(state.Count, Is.EqualTo(2));
            Assert.That(state.Select(m => m.Id).Distinct().Count(), Is.EqualTo(2));
            foreach (var m in state)
            {
                Assert.That(m.X, Is.InRange(0f, 1f)); Assert.That(m.Y, Is.InRange(0f, 1f));
                Assert.That(m.Hp, Is.LessThanOrEqualTo(m.MaxHp)); Assert.That(m.Speed, Is.InRange(0.0001f, 10f));
            }
        }

        [Test]
        public void OnlineSummonKeepsAJitterMargin()
        {
            Assert.That(GameRules.CanAffordSummon(2f, 0, false), Is.True, "offline: exact cost is enough");
            Assert.That(GameRules.CanAffordSummon(2.1f, 0, true), Is.False, "online: the server may not have regenerated yet");
            Assert.That(GameRules.CanAffordSummon(2.3f, 0, true), Is.True);
            Assert.That(GameRules.CanAffordSummon(GameRules.MaxEnergy, 9, true), Is.True, "a full meter is full on the server too");
            var s = Remote(Role.Attacker);
            Assert.That(s.Summon(6, 0.5f, 0.3f), Is.True);           // 10 -> 4
            Assert.That(s.Summon(3, 0.5f, 0.3f), Is.False);          // 4 < 4 + margin
            Run(s, 0.3f);                                            // 4.33
            Assert.That(s.Summon(3, 0.5f, 0.3f), Is.True);
        }

        [Test]
        public void MirrorAttackerSpendsEnergyButWaitsForState()
        {
            var s = Remote(Role.Attacker);
            Assert.That(s.Config.Mirror, Is.True);
            Assert.That(s.Summon(9, 0.5f, 0.45f), Is.True);
            Assert.That(s.Energy, Is.EqualTo(0));
            Assert.That(s.Monsters, Is.Empty, "the monster appears only when the defender's state says so");
            Assert.That(s.Summon(0, 0.5f, 0.45f), Is.False, "not enough energy");

            s.ApplyRemoteState(90, 25, 100, new List<RemoteMonster> { new RemoteMonster(7, 9, 0.5f, 0.225f, 230, 230, 0.1f) });
            var first = s.Monsters.Single();
            Assert.That(s.Hp, Is.EqualTo(90)); Assert.That(s.Score, Is.EqualTo(25)); Assert.That(s.TimeLeft, Is.EqualTo(100));
            Run(s, 0.5f);
            Assert.That(first.Y, Is.GreaterThan(0.225f), "extrapolated between states");
            s.ApplyRemoteState(90, 25, 99, new List<RemoteMonster> { new RemoteMonster(7, 9, 0.5f, 0.3f, 150, 230, 0.1f) });
            Assert.That(s.Monsters.Single(), Is.SameAs(first), "same id keeps the same monster for the view");
            Assert.That(first.Hp, Is.EqualTo(150));
            s.ApplyRemoteState(90, 45, 98, new List<RemoteMonster>());
            Assert.That(s.Monsters, Is.Empty);
        }

        [Test]
        public void MirrorAttackerEndsOnlyFromDefenderEnd()
        {
            var s = Remote(Role.Attacker);
            Run(s, GameRules.DuelSeconds + 5f);
            Assert.That(s.Ended, Is.False, "the defender decides the end");
            s.RemoteShot(new[] { new[] { new Vec2(-0.5f, 0), new Vec2(0.5f, 0) } }, 0.5f, 0.5f, true);
            Assert.That(s.Projectiles.Count, Is.EqualTo(1));
            Run(s, 1f);
            Assert.That(s.Projectiles, Is.Empty);
            s.RemoteEnd(false);
            Assert.That(s.Ended, Is.True); Assert.That(s.PlayerWon, Is.True, "end.win=false means the attacker won");
        }

        [Test]
        public void DefenderShotsAreRaisedForTheNetwork()
        {
            var s = Remote(Role.Defender);
            var shots = new List<Projectile>();
            s.ShotFired += shots.Add;
            s.RemoteSpawn(0, 0.5f, 0.3f);
            var circle = Enumerable.Range(0, 24).Select(i => new Vec2((float)System.Math.Cos(i / 3.8) * 100, (float)System.Math.Sin(i / 3.8) * 100)).ToArray();
            Assert.That(s.Fire(new[] { circle }, 0, 0.95f).Status, Is.EqualTo(FireStatus.Fired));
            Assert.That(shots.Count, Is.EqualTo(1));
            Assert.That(shots[0].TargetX, Is.EqualTo(s.Monsters[0].X));
        }

        [Test]
        public void ShotShapeFitsServerLimits()
        {
            var big = Enumerable.Range(0, 12).Select(k => Enumerable.Range(0, 900).Select(i => new Vec2(i / 900f - 0.7f, k / 12f)).ToArray()).ToArray();
            var shape = GameRules.ShotShape(big);
            Assert.That(shape.Length, Is.EqualTo(GameRules.MaxShotStrokes));
            Assert.That(shape.All(st => st.Length >= 2 && st.Length <= GameRules.MaxShotStrokePoints), Is.True);
            Assert.That(shape.Sum(st => st.Length), Is.LessThanOrEqualTo(GameRules.MaxShotPoints));
            Assert.That(shape.SelectMany(st => st).All(p => p.X >= -0.5f && p.X <= 0.5f && p.Y >= -0.5f && p.Y <= 0.5f), Is.True);
            Assert.That(shape[0][0].X, Is.EqualTo(-0.5f), "first point kept (clamped)");
            var dot = GameRules.ShotShape(new[] { new[] { new Vec2(0.1f, 0.1f) } });
            Assert.That(dot[0].Length, Is.EqualTo(2), "a single point becomes a 2-point stroke");
        }
    }
}
