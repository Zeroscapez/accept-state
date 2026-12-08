using System;
using System.Linq;
using AcceptState.Validator;
using Xunit;
using static AcceptState.Validator.Tests.TestUtil;

namespace AcceptState.Validator.Tests
{
    public class TableFillingTests
    {
        [Fact]
        public void TextbookExample_HMU_Figure4_8()
        {
            const string text = @"
                alphabet: 01
                start: A
                accept: C
                A 0 B
                A 1 F
                B 0 G
                B 1 C
                C 0 A
                C 1 C
                D 0 C
                D 1 G
                E 0 H
                E 1 F
                F 0 C
                F 1 G
                G 0 G
                G 1 E
                H 0 G
                H 1 C";
            Dfa d = DfaParser.Parse(text);
            var t = new DistinguishabilityTable(d);
            string names = "ACBFGDEH";
            int S(char name) => names.IndexOf(name);

            var equivalent = new[] { ("A", "E"), ("B", "H"), ("D", "F") };
            for (int p = 0; p < d.StateCount; p++)
                for (int q = p + 1; q < d.StateCount; q++)
                {
                    bool expected = equivalent.Any(e =>
                        (S(e.Item1[0]) == p && S(e.Item2[0]) == q) || (S(e.Item1[0]) == q && S(e.Item2[0]) == p));
                    Assert.Equal(expected, t.AreEquivalent(p, q));
                }

            Assert.Equal(5, Minimizer.Minimize(d).StateCount);
        }

        [Fact]
        public void WitnessIsAShortestDistinguishingString()
        {
            var rng = new Random(4);
            for (int i = 0; i < 200; i++)
            {
                Dfa d = RandomDfa(rng, "ab", 2 + rng.Next(6)).Complete();
                var t = new DistinguishabilityTable(d);
                for (int p = 0; p < d.StateCount; p++)
                    for (int q = p + 1; q < d.StateCount; q++)
                    {
                        string w = t.Witness(p, q);
                        string? shortest = AllStrings("ab", d.StateCount + 1)
                            .FirstOrDefault(s => AcceptsFrom(d, p, s) != AcceptsFrom(d, q, s));
                        if (shortest == null)
                        {
                            Assert.Null(w);
                        }
                        else
                        {
                            Assert.NotNull(w);
                            Assert.NotEqual(AcceptsFrom(d, p, w), AcceptsFrom(d, q, w));
                            Assert.Equal(shortest.Length, w.Length);
                        }
                    }
            }
        }

        [Fact]
        public void RequiresCompleteDfa()
        {
            var d = new Dfa("ab");
            d.Start = d.AddState(true);
            Assert.Throws<ArgumentException>(() => new DistinguishabilityTable(d));
        }

        private static bool AcceptsFrom(Dfa d, int q, string w)
        {
            foreach (char c in w) q = d.Next(q, c);
            return d.IsAccepting(q);
        }
    }

    public class MinimizerTests
    {
        [Fact]
        public void MinimalDfaIsEquivalentAndCannotShrinkFurther()
        {
            var rng = new Random(5);
            for (int i = 0; i < 300; i++)
            {
                Dfa d = RandomDfa(rng, "ab", 1 + rng.Next(8));
                Dfa m = Minimizer.Minimize(d);
                Assert.True(m.IsComplete);
                foreach (string w in AllStrings("ab", 8)) Assert.Equal(d.Accepts(w), m.Accepts(w));
                Assert.Equal(m.StateCount, Minimizer.Minimize(m).StateCount);

                var t = new DistinguishabilityTable(m);
                for (int p = 0; p < m.StateCount; p++)
                    for (int q = p + 1; q < m.StateCount; q++)
                        Assert.True(t.AreDistinguishable(p, q));
            }
        }

        [Fact]
        public void DivisibleBy3NeedsThreeStates()
        {
            Assert.Equal(3, Minimizer.Minimize(DfaParser.Parse(DivisibleBy3)).StateCount);
        }

        [Fact]
        public void DeadStateIsCounted()
        {
            Assert.Equal(4, Minimizer.Minimize(SubsetConstruction.ToDfa(RegexParser.Parse("ab"), "ab")).StateCount);
        }

        [Fact]
        public void UnreachableStatesAreDropped()
        {
            var d = new Dfa("a");
            int s = d.AddState(true);
            d.AddState(false);
            d.Start = s;
            d.AddTransition(s, 'a', s);
            Assert.Equal(1, Minimizer.Minimize(d).StateCount);
        }
    }

    public class EquivalenceTests
    {
        [Fact]
        public void AgreesWithBruteForceOnRandomDfas()
        {
            var rng = new Random(6);
            for (int i = 0; i < 500; i++)
            {
                Dfa a = RandomDfa(rng, "ab", 1 + rng.Next(4));
                Dfa b = RandomDfa(rng, "ab", 1 + rng.Next(4));
                var r = Equivalence.Check(a, b);
                bool bruteEqual = AllStrings("ab", 9).All(w => a.Accepts(w) == b.Accepts(w));
                Assert.Equal(bruteEqual, r.Equivalent);
                if (!r.Equivalent)
                {
                    Assert.NotEqual(a.Accepts(r.Counterexample), b.Accepts(r.Counterexample));
                    Assert.Equal(a.Accepts(r.Counterexample), r.FirstAccepts);
                }
            }
        }

        [Fact]
        public void DifferentRegexesForTheSameLanguage()
        {
            Dfa x = SubsetConstruction.ToDfa(RegexParser.Parse("(a+b)*"), "ab");
            Dfa y = SubsetConstruction.ToDfa(RegexParser.Parse("(a*b*)*"), "ab");
            Assert.True(Equivalence.Check(x, y).Equivalent);
        }

        [Fact]
        public void EmptyStringCanBeTheCounterexample()
        {
            Dfa x = SubsetConstruction.ToDfa(RegexParser.Parse("a*"), "a");
            Dfa y = SubsetConstruction.ToDfa(RegexParser.Parse("aa*"), "a");
            var r = Equivalence.Check(x, y);
            Assert.False(r.Equivalent);
            Assert.Equal("", r.Counterexample);
            Assert.True(r.FirstAccepts);
        }
    }
}
