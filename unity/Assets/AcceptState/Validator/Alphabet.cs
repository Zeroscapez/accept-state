using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace AcceptState.Validator
{
    public sealed class Alphabet : IEnumerable<char>
    {
        public const string Reserved = "()|+*εϵ∅@";

        private readonly char[] _symbols;

        public Alphabet(IEnumerable<char> symbols)
        {
            _symbols = symbols.Distinct().OrderBy(c => c).ToArray();
            if (_symbols.Length == 0)
                throw new ArgumentException("An alphabet needs at least one symbol.");
            foreach (char c in _symbols)
                if (char.IsWhiteSpace(c) || Reserved.IndexOf(c) >= 0)
                    throw new ArgumentException($"'{c}' cannot be an input symbol.");
        }

        public int Count => _symbols.Length;
        public bool Contains(char c) => Array.IndexOf(_symbols, c) >= 0;
        public Alphabet Union(Alphabet other) => new Alphabet(_symbols.Concat(other._symbols));
        public bool SameAs(Alphabet other) => _symbols.SequenceEqual(other._symbols);

        public IEnumerator<char> GetEnumerator() => ((IEnumerable<char>)_symbols).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public override string ToString() => "{" + string.Join(", ", _symbols) + "}";
    }
}
