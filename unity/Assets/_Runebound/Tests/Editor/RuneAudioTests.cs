using System;
using NUnit.Framework;

namespace Runebound.Tests
{
    public class RuneAudioTests
    {
        static Type Audio => Type.GetType("Runebound.Game.RuneAudio, Assembly-CSharp", true);

        /// <summary>Every synthesized clip is finite, audible, under the peak, has clean ends; loops are seamless; memory stays small.</summary>
        [Test]
        public void SynthesizedSoundsAreClean()
        {
            var error = (string)Audio.GetMethod("CheckSounds").Invoke(null, null);
            Assert.That(error, Is.Null);
        }

        static int Choose(bool[] busy, int[] sound, float[] start, int wanted, int limit)
            => (int)Audio.GetMethod("ChooseVoice").Invoke(null, new object[] { busy, sound, start, wanted, limit });

        /// <summary>The voice pool caps copies of one sound, prefers free voices, and steals the oldest when full.</summary>
        [Test]
        public void VoicePoolLimitsOverlap()
        {
            // Three copies of sound 2 already playing: a fourth replaces the oldest copy, not a free voice.
            var busy = new[] { true, true, true, false };
            var sound = new[] { 2, 2, 2, 0 };
            var start = new[] { 0.5f, 0.2f, 0.9f, 0f };
            Assert.That(Choose(busy, sound, start, 2, 3), Is.EqualTo(1));
            // Another sound takes the free voice.
            Assert.That(Choose(busy, sound, start, 5, 3), Is.EqualTo(3));
            // All busy: the oldest voice overall.
            busy[3] = true; sound[3] = 7; start[3] = 0.1f;
            Assert.That(Choose(busy, sound, start, 5, 3), Is.EqualTo(3));
        }
    }
}
