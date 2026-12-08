using System;
using System.Linq;
using AcceptState.Validator;
using Xunit;
using static AcceptState.Validator.Tests.TestUtil;

namespace AcceptState.Validator.Tests
{
    public class RegexParserTests
    {
        [Fact]
        public void ParsesWithCoursePrecedence()
        {
            RegexNode a = RegexNode.Sym('a'), b = RegexNode.Sym('b'), c = RegexNode.Sym('c');
            AssertSameLanguage(RegexNode.Union(a, RegexNode.Concat(b, c)), RegexParser.Parse("a+bc"));
            AssertSameLanguage(RegexNode.Union(a, RegexNode.Concat(b, c)), RegexParser.Parse("a|bc"));
            AssertSameLanguage(RegexNode.Concat(a, RegexNode.Star(b)), RegexParser.Parse("ab*"));
            AssertSameLanguage(RegexNode.Concat(RegexNode.Star(RegexNode.Union(a, b)), c), RegexParser.Parse("( a + b )* c"));
        }

        private static void AssertSameLanguage(RegexNode expected, RegexNode actual)
        {
            Assert.True(Equivalence.Check(
                SubsetConstruction.ToDfa(expected, "abc"),
                SubsetConstruction.ToDfa(actual, "abc")).Equivalent);
        }

        [Fact]
        public void StarBindsTighterThanConcat()
        {
            Dfa d = SubsetConstruction.ToDfa(RegexParser.Parse("ab*"), "ab");
            Assert.True(d.Accepts("abbb"));
            Assert.False(d.Accepts("abab"));
        }

        [Fact]
        public void EpsilonAndEmptySet()
        {
            Assert.True(SubsetConstruction.ToDfa(RegexParser.Parse("ε"), "a").Accepts(""));
            Assert.True(SubsetConstruction.ToDfa(RegexParser.Parse("@"), "a").Accepts(""));
            Dfa empty = SubsetConstruction.ToDfa(RegexParser.Parse("∅"), "a");
            Assert.All(AllStrings("a", 5), w => Assert.False(empty.Accepts(w)));
            Assert.True(SubsetConstruction.ToDfa(RegexParser.Parse("∅*"), "a").Accepts(""));
        }

        [Theory]
        [InlineData("(ab")]
        [InlineData("a+")]
        [InlineData("*a")]
        [InlineData("a)")]
        public void RejectsMalformed(string text)
        {
            Assert.Throws<FormatException>(() => RegexParser.Parse(text));
        }
    }

    public class ThompsonTests
    {
        [Fact]
        public void FragmentShapeForSymbolUnionConcatStar()
        {
            Assert.Equal(2, Thompson.Build(RegexParser.Parse("a"), "ab").StateCount);
            Assert.Equal(6, Thompson.Build(RegexParser.Parse("a+b"), "ab").StateCount);
            Assert.Equal(4, Thompson.Build(RegexParser.Parse("ab"), "ab").StateCount);
            Assert.Equal(4, Thompson.Build(RegexParser.Parse("a*"), "ab").StateCount);
        }

        [Fact]
        public void OneStartOneAcceptNoEdgesIntoStartOrOutOfAccept()
        {
            var rng = new Random(1);
            for (int i = 0; i < 200; i++)
            {
                Nfa n = Thompson.Build(RandomRegex(rng, "ab", 4), "ab");
                Assert.Single(n.Accepting);
                int f = n.Accepting.Single();
                Assert.DoesNotContain(n.Transitions, t => t.to == n.Start);
                Assert.DoesNotContain(n.Transitions, t => t.from == f);
            }
        }

        [Theory]
        [InlineData("(a+b)*abb", "abb", true)]
        [InlineData("(a+b)*abb", "babb", true)]
        [InlineData("(a+b)*abb", "abba", false)]
        [InlineData("(a+b)*abb", "", false)]
        [InlineData("a*b*", "", true)]
        [InlineData("a*b*", "aabbb", true)]
        [InlineData("a*b*", "aba", false)]
        public void AcceptsTheRightStrings(string regex, string w, bool expected)
        {
            Assert.Equal(expected, Thompson.Build(RegexParser.Parse(regex), "ab").Accepts(w));
        }

        [Fact]
        public void EClose()
        {
            Nfa n = Thompson.Build(RegexParser.Parse("a*"), "a");
            var closure = n.EClose(n.Start);
            Assert.Contains(n.Start, closure);
            Assert.Contains(n.Accepting.Single(), closure);
            Assert.Equal(3, closure.Count);
        }

        [Fact]
        public void ThrowsOnSymbolOutsideAlphabet()
        {
            Assert.Throws<ArgumentException>(() => Thompson.Build(RegexParser.Parse("ac"), "ab"));
        }
    }

    public class SubsetConstructionTests
    {
        [Fact]
        public void ResultIsCompleteAndMatchesNfaOnRandomInputs()
        {
            var rng = new Random(2);
            for (int i = 0; i < 300; i++)
            {
                Nfa n = RandomNfa(rng, "ab", 1 + rng.Next(6));
                Dfa d = SubsetConstruction.ToDfa(n);
                Assert.True(d.IsComplete);
                foreach (string w in AllStrings("ab", 7))
                    Assert.Equal(n.Accepts(w), d.Accepts(w));
            }
        }

        [Fact]
        public void RegexToDfaMatchesRegexNfa()
        {
            var rng = new Random(3);
            for (int i = 0; i < 300; i++)
            {
                RegexNode r = RandomRegex(rng, "ab", 4);
                Nfa n = Thompson.Build(r, "ab");
                Dfa d = SubsetConstruction.ToDfa(n);
                foreach (string w in AllStrings("ab", 7))
                    Assert.Equal(n.Accepts(w), d.Accepts(w));
            }
        }

        [Fact]
        public void TextbookExample_EndsIn01()
        {
            var n = new Nfa("01");
            int q0 = n.AddState(), q1 = n.AddState(), q2 = n.AddState(accepting: true);
            n.Start = q0;
            n.AddTransition(q0, '0', q0);
            n.AddTransition(q0, '1', q0);
            n.AddTransition(q0, '0', q1);
            n.AddTransition(q1, '1', q2);
            Dfa d = SubsetConstruction.ToDfa(n, out var subsets);
            Assert.Equal(3, d.StateCount);
            Assert.Contains(subsets, s => s.SetEquals(new[] { q0, q2 }));
        }

        [Fact]
        public void EmptySetBecomesDeadState()
        {
            Dfa d = SubsetConstruction.ToDfa(RegexParser.Parse("a"), "ab");
            Assert.Equal(3, d.StateCount);
            Assert.True(d.IsComplete);
        }
    }
}
