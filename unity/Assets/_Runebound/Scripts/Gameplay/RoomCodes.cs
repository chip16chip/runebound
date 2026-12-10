using System;
using System.Text;

namespace Runebound.Gameplay
{
    /// <summary>
    /// Day 4 join-by-code: short room codes that are easy to read aloud or type on a phone. The alphabet leaves out
    /// 0/O and 1/I, so a code read from another screen cannot be mistyped between look-alike characters.
    /// 32^5 ≈ 33.5 million codes; the server lookup still guards against a collision with a room already open.
    /// </summary>
    public static class RoomCodes
    {
        public const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        public const int Length = 5;

        public static string Generate(Func<double> random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            var code = new StringBuilder(Length);
            for (var i = 0; i < Length; i++)
            {
                var index = (int)(random() * Alphabet.Length);
                code.Append(Alphabet[Math.Max(0, Math.Min(Alphabet.Length - 1, index))]);
            }
            return code.ToString();
        }

        /// <summary>What the player typed, made comparable: upper case, without spaces or dashes.</summary>
        public static string Normalize(string text)
        {
            var code = new StringBuilder();
            foreach (var c in (text ?? "").Trim().ToUpperInvariant())
                if (c != ' ' && c != '-') code.Append(c);
            return code.ToString();
        }

        /// <summary>True for a code this game generates (Day 3 hand-typed codes like ROOM1 still work on the server).</summary>
        public static bool IsGenerated(string code)
        {
            if (code == null || code.Length != Length) return false;
            foreach (var c in code) if (Alphabet.IndexOf(c) < 0) return false;
            return true;
        }
    }
}
