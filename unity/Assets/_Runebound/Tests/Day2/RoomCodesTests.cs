using System;
using NUnit.Framework;
using Runebound.Gameplay;

namespace Runebound.Tests
{
    /// <summary>Day 4: room codes for join-by-code.</summary>
    public class RoomCodesTests
    {
        [Test]
        public void GeneratedCodesAreShortReadableAndValidOnTheServer()
        {
            var random = new Random(42);
            for (var i = 0; i < 2000; i++)
            {
                var code = RoomCodes.Generate(random.NextDouble);
                Assert.That(code.Length, Is.EqualTo(5));
                Assert.That(RoomCodes.IsGenerated(code), Is.True, code);
                Assert.That(code, Does.Not.Contain("0").And.Not.Contain("O").And.Not.Contain("1").And.Not.Contain("I"));
                Assert.That(code, Does.Match("^[A-Z0-9][A-Z0-9_-]{0,11}$"), "same pattern as backend ROOM");
            }
        }

        [Test]
        public void GeneratorEdgesStayInsideTheAlphabet()
        {
            Assert.That(RoomCodes.Generate(() => 0.0), Is.EqualTo("22222"));
            Assert.That(RoomCodes.Generate(() => 0.9999999), Is.EqualTo("ZZZZZ"));
            Assert.That(RoomCodes.Generate(() => 1.0), Is.EqualTo("ZZZZZ"), "a random source returning 1 must not overflow");
        }

        [TestCase(" k7m2p ", "K7M2P")]
        [TestCase("k7-m2 p", "K7M2P")]
        [TestCase(null, "")]
        public void NormalizeAcceptsWhatPlayersType(string typed, string expected)
        {
            Assert.That(RoomCodes.Normalize(typed), Is.EqualTo(expected));
        }

        [TestCase("ROOM1", false)]
        [TestCase("K7M2O", false)]
        [TestCase("K7M2", false)]
        [TestCase("K7M2P", true)]
        public void IsGeneratedRejectsLookAlikesAndOldCodes(string code, bool expected)
        {
            Assert.That(RoomCodes.IsGenerated(code), Is.EqualTo(expected));
        }
    }
}
