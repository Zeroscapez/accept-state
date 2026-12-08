using System;
using System.Collections.Generic;
using System.Linq;

namespace AcceptState.Validator
{
    public sealed class Nfa
    {
        private readonly List<List<(char? symbol, int to)>> _moves = new List<List<(char? symbol, int to)>>();
        private readonly HashSet<int> _accepting = new HashSet<int>();

        public Nfa(IEnumerable<char> alphabet)
        {
            Alphabet = new Alphabet(alphabet);
        }

        public Alphabet Alphabet { get; }
        public int StateCount => _moves.Count;
        public int Start { get; set; } = -1;
        public IReadOnlyCollection<int> Accepting => _accepting;

        public int AddState(bool accepting = false)
        {
            _moves.Add(new List<(char? symbol, int to)>());
            int id = _moves.Count - 1;
            if (accepting) _accepting.Add(id);
            return id;
        }

        public void SetAccepting(int state, bool accepting)
        {
            CheckState(state);
            if (accepting) _accepting.Add(state); else _accepting.Remove(state);
        }

        public bool IsAccepting(int state) => _accepting.Contains(state);

        public void AddTransition(int from, char? symbol, int to)
        {
            CheckState(from);
            CheckState(to);
            if (symbol.HasValue && !Alphabet.Contains(symbol.Value))
                throw new ArgumentException($"Symbol '{symbol}' is not in the alphabet {Alphabet}.");
            if (!_moves[from].Contains((symbol, to)))
                _moves[from].Add((symbol, to));
        }

        public void AddEpsilon(int from, int to) => AddTransition(from, null, to);

        public IEnumerable<(int from, char? symbol, int to)> Transitions =>
            _moves.SelectMany((list, from) => list.Select(m => (from, m.symbol, m.to)));

        public SortedSet<int> EClose(IEnumerable<int> states)
        {
            var closure = new SortedSet<int>();
            var stack = new Stack<int>();
            foreach (int q in states)
                if (closure.Add(q)) stack.Push(q);
            while (stack.Count > 0)
            {
                int q = stack.Pop();
                foreach (var (symbol, to) in _moves[q])
                    if (symbol == null && closure.Add(to)) stack.Push(to);
            }
            return closure;
        }

        public SortedSet<int> EClose(int state) => EClose(new[] { state });

        public SortedSet<int> Step(IEnumerable<int> states, char a)
        {
            var next = new List<int>();
            foreach (int q in states)
                foreach (var (symbol, to) in _moves[q])
                    if (symbol == a) next.Add(to);
            return EClose(next);
        }

        public SortedSet<int> InitialStates() =>
            Start < 0 ? new SortedSet<int>() : EClose(Start);

        public bool Accepts(string input)
        {
            var current = InitialStates();
            foreach (char c in input)
            {
                if (!Alphabet.Contains(c)) return false;
                current = Step(current, c);
                if (current.Count == 0) return false;
            }
            return current.Any(IsAccepting);
        }

        private void CheckState(int q)
        {
            if (q < 0 || q >= StateCount)
                throw new ArgumentOutOfRangeException(nameof(q), $"No state {q} (the NFA has {StateCount}).");
        }
    }
}
