using System;
using System.Collections.Generic;
using System.Linq;

namespace AcceptState.Validator
{
    public enum Verdict
    {
        Correct,
        Incorrect,
        Invalid,
    }

    public sealed class ValidationResult
    {
        public Verdict Verdict { get; internal set; }

        public List<string> Problems { get; } = new List<string>();

        public string Counterexample { get; internal set; }

        public bool CounterexampleInTarget { get; internal set; }

        public int MinimalStateCount { get; internal set; }

        public int AnswerStateCount { get; internal set; } = -1;

        public bool EarnedStar { get; internal set; }

        public string Message
        {
            get
            {
                switch (Verdict)
                {
                    case Verdict.Invalid:
                        return string.Join(" ", Problems);
                    case Verdict.Incorrect:
                        string shown = Counterexample.Length == 0 ? "the empty string ε" : $"\"{Counterexample}\"";
                        return CounterexampleInTarget
                            ? $"Not quite: your machine rejects {shown}, but it should accept it."
                            : $"Not quite: your machine accepts {shown}, but it should reject it.";
                    default:
                        if (EarnedStar) return "Accepted! Your machine has the fewest states possible, so you earn a star.";
                        if (AnswerStateCount > 0)
                            return $"Accepted! It can be done with {MinimalStateCount} states (yours has {AnswerStateCount}).";
                        return "Accepted!";
                }
            }
        }
    }

    public sealed class LevelValidator
    {
        public LevelValidator(Dfa target)
        {
            if (target.Start < 0) throw new ArgumentException("The target DFA has no start state.");
            Alphabet = target.Alphabet;
            Target = Minimizer.Minimize(target);
        }

        public static LevelValidator FromRegex(string regex, IEnumerable<char> alphabet) =>
            new LevelValidator(SubsetConstruction.ToDfa(RegexParser.Parse(regex), alphabet));

        public static LevelValidator FromDfaText(string text) =>
            new LevelValidator(DfaParser.Parse(text));

        public Alphabet Alphabet { get; }

        public Dfa Target { get; }

        public bool TargetAccepts(string w) => Target.Accepts(w);

        public ValidationResult Validate(Dfa answer)
        {
            var result = new ValidationResult { MinimalStateCount = Target.StateCount };
            if (answer.StateCount == 0) result.Problems.Add("Place at least one state.");
            else if (answer.Start < 0) result.Problems.Add("Choose a start state.");
            CheckAlphabet(answer.Alphabet, result);
            if (result.Problems.Count > 0) { result.Verdict = Verdict.Invalid; return result; }

            Dfa completed = answer.WithAlphabet(Alphabet).Complete().RemoveUnreachable();
            result.AnswerStateCount = completed.StateCount;
            Compare(completed, result);
            result.EarnedStar = result.Verdict == Verdict.Correct
                                && result.AnswerStateCount <= result.MinimalStateCount;
            return result;
        }

        public ValidationResult Validate(Nfa answer)
        {
            var result = new ValidationResult { MinimalStateCount = Target.StateCount };
            if (answer.StateCount == 0) result.Problems.Add("Place at least one state.");
            else if (answer.Start < 0) result.Problems.Add("Choose a start state.");
            CheckAlphabet(answer.Alphabet, result);
            if (result.Problems.Count > 0) { result.Verdict = Verdict.Invalid; return result; }

            Compare(SubsetConstruction.ToDfa(answer), result);
            return result;
        }

        public ValidationResult Validate(RegexNode answer)
        {
            var result = new ValidationResult { MinimalStateCount = Target.StateCount };
            foreach (char c in answer.Symbols().Where(c => !Alphabet.Contains(c)).OrderBy(c => c))
                result.Problems.Add($"'{c}' is not in this level's alphabet {Alphabet}.");
            if (result.Problems.Count > 0) { result.Verdict = Verdict.Invalid; return result; }

            Compare(SubsetConstruction.ToDfa(answer, Alphabet), result);
            return result;
        }

        private void CheckAlphabet(Alphabet used, ValidationResult result)
        {
            foreach (char c in used.Where(c => !Alphabet.Contains(c)))
                result.Problems.Add($"'{c}' is not in this level's alphabet {Alphabet}.");
        }

        private void Compare(Dfa answerDfa, ValidationResult result)
        {
            EquivalenceResult eq = Equivalence.Check(answerDfa, Target);
            if (eq.Equivalent)
            {
                result.Verdict = Verdict.Correct;
                return;
            }
            result.Verdict = Verdict.Incorrect;
            result.Counterexample = eq.Counterexample;
            result.CounterexampleInTarget = !eq.FirstAccepts;
        }
    }
}
