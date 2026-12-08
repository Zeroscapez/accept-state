using System;
using System.Collections.Generic;
using System.Linq;
using AcceptState.Validator;

namespace AcceptState.Validator.Tests
{
    internal static class TestUtil
    {
        public static IEnumerable<string> AllStrings(string alphabet, int maxLength)
        {
            var level = new List<string> { "" };
            for (int len = 0; len <= maxLength; len++)
            {
                foreach (string s in level) yield return s;
                level = level.SelectMany(s => alphabet.Select(c => s + c)).ToList();
            }
        }

        public const string DivisibleBy3 = @"
            alphabet: 01
            start: r0
            accept: r0
            r0 0 r0
            r0 1 r1
            r1 0 r2
            r1 1 r0
            r2 0 r1
            r2 1 r2";

        public static bool IsDivisibleBy3(string bits) =>
            bits.Aggregate(0, (r, c) => (2 * r + (c - '0')) % 3) == 0;

        public static RegexNode RandomRegex(Random rng, string alphabet, int depth)
        {
            if (depth == 0 || rng.Next(4) == 0)
            {
                int k = rng.Next(alphabet.Length + 2);
                if (k < alphabet.Length) return RegexNode.Sym(alphabet[k]);
                return k == alphabet.Length ? RegexNode.Epsilon : RegexNode.Sym(alphabet[0]);
            }
            switch (rng.Next(3))
            {
                case 0: return RegexNode.Union(RandomRegex(rng, alphabet, depth - 1), RandomRegex(rng, alphabet, depth - 1));
                case 1: return RegexNode.Concat(RandomRegex(rng, alphabet, depth - 1), RandomRegex(rng, alphabet, depth - 1));
                default: return RegexNode.Star(RandomRegex(rng, alphabet, depth - 1));
            }
        }

        public static Dfa RandomDfa(Random rng, string alphabet, int states)
        {
            var dfa = new Dfa(alphabet);
            for (int i = 0; i < states; i++) dfa.AddState(rng.Next(2) == 0);
            dfa.Start = 0;
            for (int q = 0; q < states; q++)
                foreach (char a in alphabet)
                    if (rng.Next(6) != 0) dfa.AddTransition(q, a, rng.Next(states));
            return dfa;
        }

        public static Nfa RandomNfa(Random rng, string alphabet, int states)
        {
            var nfa = new Nfa(alphabet);
            for (int i = 0; i < states; i++) nfa.AddState(rng.Next(3) == 0);
            nfa.Start = 0;
            int moves = states * 2;
            for (int i = 0; i < moves; i++)
            {
                int k = rng.Next(alphabet.Length + 1);
                char? sym = k < alphabet.Length ? alphabet[k] : (char?)null;
                nfa.AddTransition(rng.Next(states), sym, rng.Next(states));
            }
            return nfa;
        }
    }
}
