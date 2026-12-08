using System.Linq;
using AcceptState.Validator;
using Xunit;
using static AcceptState.Validator.Tests.TestUtil;

namespace AcceptState.Validator.Tests
{
    public class LevelValidatorTests
    {
        [Fact]
        public void TargetFromDfaTextMatchesItsDefinition()
        {
            var v = LevelValidator.FromDfaText(DivisibleBy3);
            foreach (string w in AllStrings("01", 10))
                Assert.Equal(IsDivisibleBy3(w), v.TargetAccepts(w));
        }

        [Fact]
        public void MinimalCorrectDfaEarnsStar()
        {
            var v = LevelValidator.FromDfaText(DivisibleBy3);
            Dfa answer = DfaParser.Parse(DivisibleBy3);
            var r = v.Validate(answer);
            Assert.Equal(Verdict.Correct, r.Verdict);
            Assert.True(r.EarnedStar);
            Assert.Equal(3, r.AnswerStateCount);
        }

        [Fact]
        public void CorrectButBiggerDfaHasNoStar()
        {
            var v = LevelValidator.FromDfaText(DivisibleBy3);
            Dfa answer = DfaParser.Parse(@"
                alphabet: 01
                start: z
                accept: z r0
                z 0 r0
                z 1 r1
                r0 0 r0
                r0 1 r1
                r1 0 r2
                r1 1 r0
                r2 0 r1
                r2 1 r2");
            var r = v.Validate(answer);
            Assert.Equal(Verdict.Correct, r.Verdict);
            Assert.False(r.EarnedStar);
            Assert.Equal(4, r.AnswerStateCount);
            Assert.Contains("3 states", r.Message);
        }

        [Fact]
        public void PartialDfaWithoutDeadStateStillEarnsStar()
        {
            var v = LevelValidator.FromRegex("aa*bb*", "ab");
            Assert.Equal(4, v.Target.StateCount);

            var d = new Dfa("ab");
            int s = d.AddState(), a = d.AddState(), b = d.AddState(true);
            d.Start = s;
            d.AddTransition(s, 'a', a);
            d.AddTransition(a, 'a', a);
            d.AddTransition(a, 'b', b);
            d.AddTransition(b, 'b', b);

            var r = v.Validate(d);
            Assert.Equal(Verdict.Correct, r.Verdict);
            Assert.Equal(4, r.AnswerStateCount);
            Assert.True(r.EarnedStar);
        }

        [Fact]
        public void WrongDfaGetsShortestCounterexample()
        {
            var v = LevelValidator.FromDfaText(DivisibleBy3);
            Dfa wrong = DfaParser.Parse(@"
                alphabet: 01
                start: s
                accept: z
                s 0 z
                s 1 o
                z 0 z
                z 1 o
                o 0 z
                o 1 o");
            var r = v.Validate(wrong);
            Assert.Equal(Verdict.Incorrect, r.Verdict);
            Assert.Equal(IsDivisibleBy3(r.Counterexample), r.CounterexampleInTarget);
            Assert.NotEqual(wrong.Accepts(r.Counterexample), IsDivisibleBy3(r.Counterexample));
            Assert.Equal("", r.Counterexample);
            Assert.Contains("rejects the empty string", r.Message);
        }

        [Fact]
        public void MissingStartStateIsInvalid()
        {
            var v = LevelValidator.FromRegex("a*", "a");
            var d = new Dfa("a");
            d.AddState(true);
            var r = v.Validate(d);
            Assert.Equal(Verdict.Invalid, r.Verdict);
            Assert.Contains("start", r.Message);
        }

        [Fact]
        public void SymbolOutsideLevelAlphabetIsInvalid()
        {
            var v = LevelValidator.FromRegex("a*", "a");
            var d = new Dfa("ab");
            d.Start = d.AddState(true);
            d.AddTransition(0, 'b', 0);
            Assert.Equal(Verdict.Invalid, v.Validate(d).Verdict);
        }

        [Fact]
        public void NfaAndRegexAnswersUseTheSameValidator()
        {
            var v = LevelValidator.FromRegex("(0+1)*01", "01");

            var n = new Nfa("01");
            int q0 = n.AddState(), q1 = n.AddState(), q2 = n.AddState(true);
            n.Start = q0;
            n.AddTransition(q0, '0', q0);
            n.AddTransition(q0, '1', q0);
            n.AddTransition(q0, '0', q1);
            n.AddTransition(q1, '1', q2);
            Assert.Equal(Verdict.Correct, v.Validate(n).Verdict);

            Assert.Equal(Verdict.Correct, v.Validate(RegexParser.Parse("(0*1*)*01")).Verdict);
            var wrong = v.Validate(RegexParser.Parse("(0+1)*1"));
            Assert.Equal(Verdict.Incorrect, wrong.Verdict);
            Assert.Equal("1", wrong.Counterexample);
            Assert.False(wrong.CounterexampleInTarget);
            Assert.False(wrong.EarnedStar);
        }

        [Fact]
        public void EpsilonNfaAnswer()
        {
            var v = LevelValidator.FromRegex("a*b*", "ab");
            var n = new Nfa("ab");
            int p = n.AddState(), q = n.AddState(true);
            n.Start = p;
            n.AddTransition(p, 'a', p);
            n.AddEpsilon(p, q);
            n.AddTransition(q, 'b', q);
            Assert.Equal(Verdict.Correct, v.Validate(n).Verdict);
        }

        [Fact]
        public void Level2_ThirdFromEnd_FourStateNfaIsCorrect_MinimalDfaHasEight()
        {
            var v = LevelValidator.FromRegex("(0+1)*1(0+1)(0+1)", "01");
            Assert.Equal(8, v.Target.StateCount);
            var n = new Nfa("01");
            int q0 = n.AddState(), q1 = n.AddState(), q2 = n.AddState(), q3 = n.AddState(true);
            n.Start = q0;
            n.AddTransition(q0, '0', q0);
            n.AddTransition(q0, '1', q0);
            n.AddTransition(q0, '1', q1);
            n.AddTransition(q1, '0', q2);
            n.AddTransition(q1, '1', q2);
            n.AddTransition(q2, '0', q3);
            n.AddTransition(q2, '1', q3);
            Assert.Equal(Verdict.Correct, v.Validate(n).Verdict);
        }

        [Fact]
        public void Level3_EveryAFollowedByB()
        {
            var v = LevelValidator.FromRegex("(b+ab)*", "ab");
            Assert.Equal(Verdict.Correct, v.Validate(RegexParser.Parse("b*(abb*)*")).Verdict);
            var wrong = v.Validate(RegexParser.Parse("(a+b)*b"));
            Assert.Equal(Verdict.Incorrect, wrong.Verdict);
            Assert.Equal("", wrong.Counterexample);
        }
    }
}
