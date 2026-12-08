using AcceptState.Validator;
using UnityEngine;

namespace AcceptState.Game
{
    public enum TargetKind { Regex, DfaText }

    public enum AnswerKind { Dfa, Nfa, Regex }

    [CreateAssetMenu(menuName = "Accept State/Level", fileName = "Level")]
    public class LevelDefinition : ScriptableObject
    {
        public string title = "Level 1";
        public AnswerKind answerKind = AnswerKind.Dfa;
        [TextArea] public string description = "Build a DFA for ...";
        [Tooltip("Input symbols, e.g. \"01\" or \"ab\".")]
        public string alphabet = "01";
        public TargetKind targetKind = TargetKind.Regex;
        [Tooltip("Course notation: + or | for union, * for star, ε or @ for the empty string.")]
        public string targetRegex = "(0+1)*01";
        [TextArea(6, 20)]
        [Tooltip("See DfaParser: 'alphabet:', 'start:', 'accept:' lines, then 'from symbol to' lines.")]
        public string targetDfa = "";
        [Tooltip("Strings animated by \"Run tests\". The empty string is allowed.")]
        public string[] testStrings = { "", "0", "1", "01", "10", "101", "0101" };

        public LevelValidator CreateValidator() =>
            targetKind == TargetKind.Regex
                ? LevelValidator.FromRegex(targetRegex, alphabet)
                : LevelValidator.FromDfaText(targetDfa);

        public static LevelDefinition Create(AnswerKind answer, string title, string description, string alphabet,
            TargetKind kind, string target, params string[] tests)
        {
            var level = CreateInstance<LevelDefinition>();
            level.answerKind = answer;
            level.title = title;
            level.description = description;
            level.alphabet = alphabet;
            level.targetKind = kind;
            if (kind == TargetKind.Regex) level.targetRegex = target; else level.targetDfa = target;
            level.testStrings = tests;
            return level;
        }
    }

    public static class BuiltInLevels
    {
        public static LevelDefinition ForNumber(int n)
        {
            switch (n)
            {
                case 2: return ThirdFromEndIs1();
                case 3: return EveryAFollowedByB();
                default: return DivisibleBy3();
            }
        }

        public static LevelDefinition DivisibleBy3() => LevelDefinition.Create(AnswerKind.Dfa,
            "Level 1: Divisible by 3",
            "Accept binary numbers divisible by 3. Read left to right; the empty string counts as 0.",
            "01", TargetKind.DfaText,
            "alphabet: 01\nstart: r0\naccept: r0\nr0 0 r0\nr0 1 r1\nr1 0 r2\nr1 1 r0\nr2 0 r1\nr2 1 r2",
            "", "0", "1", "11", "110", "1001", "111", "1100");

        public static LevelDefinition AbNotBa() => LevelDefinition.Create(AnswerKind.Dfa,
            "Level 1b: ab but not ba",
            "Accept strings that contain ab but do not contain ba.",
            "ab", TargetKind.Regex, "aa*bb*",
            "", "ab", "ba", "aabb", "abab", "b", "aaab");

        public static LevelDefinition ThirdFromEndIs1() => LevelDefinition.Create(AnswerKind.Nfa,
            "Level 2: Third from the end",
            "Build an NFA that accepts binary strings whose third symbol from the end is 1. You may use several arrows on one symbol, and ε-moves.",
            "01", TargetKind.Regex, "(0+1)*1(0+1)(0+1)",
            "", "100", "011", "1000", "0100", "10101", "11011");

        public static LevelDefinition EveryAFollowedByB() => LevelDefinition.Create(AnswerKind.Regex,
            "Level 3: Every a is followed by b",
            "Write a regular expression for strings over {a, b} in which every a is immediately followed by b.",
            "ab", TargetKind.Regex, "(b+ab)*",
            "", "b", "ab", "ba", "abb", "aab", "babab");
    }
}
