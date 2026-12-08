using System;
using System.Collections.Generic;

namespace AcceptState.Validator
{
    public abstract class RegexNode
    {
        public static RegexNode Sym(char a) => new SymbolNode(a);
        public static readonly RegexNode Epsilon = new EpsilonNode();
        public static readonly RegexNode Empty = new EmptyNode();
        public static RegexNode Union(RegexNode l, RegexNode r) => new UnionNode(l, r);
        public static RegexNode Concat(RegexNode l, RegexNode r) => new ConcatNode(l, r);
        public static RegexNode Star(RegexNode e) => new StarNode(e);

        public HashSet<char> Symbols()
        {
            var set = new HashSet<char>();
            CollectSymbols(set);
            return set;
        }

        internal abstract void CollectSymbols(HashSet<char> set);
    }

    public sealed class SymbolNode : RegexNode
    {
        public SymbolNode(char symbol) { Symbol = symbol; }
        public char Symbol { get; }
        internal override void CollectSymbols(HashSet<char> set) => set.Add(Symbol);
        public override string ToString() => Symbol.ToString();
    }

    public sealed class EpsilonNode : RegexNode
    {
        internal override void CollectSymbols(HashSet<char> set) { }
        public override string ToString() => "ε";
    }

    public sealed class EmptyNode : RegexNode
    {
        internal override void CollectSymbols(HashSet<char> set) { }
        public override string ToString() => "∅";
    }

    public sealed class UnionNode : RegexNode
    {
        public UnionNode(RegexNode left, RegexNode right) { Left = left; Right = right; }
        public RegexNode Left { get; }
        public RegexNode Right { get; }
        internal override void CollectSymbols(HashSet<char> set) { Left.CollectSymbols(set); Right.CollectSymbols(set); }
        public override string ToString() => $"({Left}+{Right})";
    }

    public sealed class ConcatNode : RegexNode
    {
        public ConcatNode(RegexNode left, RegexNode right) { Left = left; Right = right; }
        public RegexNode Left { get; }
        public RegexNode Right { get; }
        internal override void CollectSymbols(HashSet<char> set) { Left.CollectSymbols(set); Right.CollectSymbols(set); }
        public override string ToString() => $"{Left}{Right}";
    }

    public sealed class StarNode : RegexNode
    {
        public StarNode(RegexNode inner) { Inner = inner; }
        public RegexNode Inner { get; }
        internal override void CollectSymbols(HashSet<char> set) => Inner.CollectSymbols(set);
        public override string ToString() => $"({Inner})*";
    }

    public sealed class RegexParser
    {
        private readonly string _text;
        private int _pos;

        private RegexParser(string text)
        {
            _text = text.Replace(" ", "");
        }

        public static RegexNode Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var parser = new RegexParser(text);
            if (parser._text.Length == 0) return RegexNode.Epsilon;
            RegexNode result = parser.ParseUnion();
            if (parser._pos != parser._text.Length)
                throw parser.Error($"Unexpected '{parser._text[parser._pos]}'");
            return result;
        }

        private char? Peek => _pos < _text.Length ? _text[_pos] : (char?)null;

        private RegexNode ParseUnion()
        {
            RegexNode left = ParseConcat();
            while (Peek == '+' || Peek == '|')
            {
                _pos++;
                left = RegexNode.Union(left, ParseConcat());
            }
            return left;
        }

        private RegexNode ParseConcat()
        {
            RegexNode left = ParseStar();
            while (Peek.HasValue && Peek != '+' && Peek != '|' && Peek != ')')
                left = RegexNode.Concat(left, ParseStar());
            return left;
        }

        private RegexNode ParseStar()
        {
            RegexNode node = ParseAtom();
            while (Peek == '*')
            {
                _pos++;
                node = RegexNode.Star(node);
            }
            return node;
        }

        private RegexNode ParseAtom()
        {
            char? c = Peek;
            if (c == null) throw Error("Unexpected end of expression");
            _pos++;
            switch (c.Value)
            {
                case '(':
                    RegexNode inner = ParseUnion();
                    if (Peek != ')') throw Error("Missing ')'");
                    _pos++;
                    return inner;
                case 'ε':
                case 'ϵ':
                case '@':
                    return RegexNode.Epsilon;
                case '∅':
                    return RegexNode.Empty;
                case ')':
                case '+':
                case '|':
                case '*':
                    _pos--;
                    throw Error($"Unexpected '{c}'");
                default:
                    return RegexNode.Sym(c.Value);
            }
        }

        private FormatException Error(string message) =>
            new FormatException($"{message} at position {_pos} in \"{_text}\".");
    }
}
