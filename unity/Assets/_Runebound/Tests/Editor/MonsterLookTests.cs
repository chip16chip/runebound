using System;
using NUnit.Framework;

namespace Runebound.Tests
{
    public class MonsterLookTests
    {
        /// <summary>Every monster kind has a look in ArenaView, and each builds a mesh that stays between the ground and its HP bar.</summary>
        [Test]
        public void EveryMonsterKindHasABuildableLook()
        {
            var type = Type.GetType("Runebound.Game.ArenaView, Assembly-CSharp", true);
            var error = (string)type.GetMethod("CheckMonsterLooks").Invoke(null, null);
            Assert.That(error, Is.Null);
        }
    }
}
