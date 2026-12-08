using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AcceptState.Validator
{
    public sealed class Dfa
    {
        private readonly Dictionary<(int state, char symbol), int> _delta =
            new Dictionary<(int state, char symbol), int>();
        private readonly HashSet<int> _accepting = new HashSet<int>();

        public Dfa(IEnumerable<char> alphabet)
        {
            Alphabet = new Alphabet(alphabet);
        }

        public Alphabet Alphabet { get; }
        public int StateCount { get; private set; }

        public int Start { get; set; } = -1;

        public IReadOnlyCollection<int> Accepting => _accepting;

        public int AddState(bool accepting = false)
        {
            int id = StateCount++;
            if (accepting) _accepting.Add(id);
            return id;
        }

        public void SetAccepting(int state, bool accepting)
        {
            CheckState(state);
            if (accepting) _accepting.Add(state); else _accepting.Remove(state);
        }

        public bool IsAccepting(int state) => _accepting.Contains(state);

        public bool TryAddTransition(int from, char symbol, int to)
        {
            CheckState(from);
            CheckState(to);
            if (!Alphabet.Contains(symbol))
                throw new ArgumentException($"Symbol '{symbol}' is not in the alphabet {Alphabet}.");
            if (_delta.ContainsKey((from, symbol))) return false;
            _delta[(from, symbol)] = to;
            return true;
        }

        public void AddTransition(int from, char symbol, int to)
        {
            if (!TryAddTransition(from, symbol, to))
                throw new InvalidOperationException(
                    $"State {from} already has a transition on '{symbol}'.");
        }

        public int Next(int state, char symbol) =>
            _delta.TryGetValue((state, symbol), out int to) ? to : -1;

        public IEnumerable<(int from, char symbol, int to)> Transitions =>
            _delta.Select(kv => (kv.Key.state, kv.Key.symbol, kv.Value));

        public bool IsComplete =>
            Enumerable.Range(0, StateCount).All(q => Alphabet.All(a => _delta.ContainsKey((q, a))));

        public bool Accepts(string input)
        {
            if (Start < 0) return false;
            int q = Start;
            foreach (char c in input)
            {
                if (!Alphabet.Contains(c)) return false;
                q = Next(q, c);
                if (q < 0) return false;
            }
            return _accepting.Contains(q);
        }

        public Dfa Complete()
        {
            Dfa copy = Clone();
            if (copy.IsComplete) return copy;
            int dead = copy.AddState();
            for (int q = 0; q < copy.StateCount; q++)
                foreach (char a in copy.Alphabet)
                    if (!copy._delta.ContainsKey((q, a)))
                        copy._delta[(q, a)] = dead;
            return copy;
        }

        public HashSet<int> ReachableStates()
        {
            var seen = new HashSet<int>();
            if (Start < 0) return seen;
            var stack = new Stack<int>();
            stack.Push(Start);
            seen.Add(Start);
            while (stack.Count > 0)
            {
                int q = stack.Pop();
                foreach (char a in Alphabet)
                {
                    int p = Next(q, a);
                    if (p >= 0 && seen.Add(p)) stack.Push(p);
                }
            }
            return seen;
        }

        public Dfa RemoveUnreachable()
        {
            if (Start < 0) throw new InvalidOperationException("The DFA has no start state.");
            var map = new Dictionary<int, int>();
            var result = new Dfa(Alphabet);
            var queue = new Queue<int>();
            map[Start] = result.AddState(IsAccepting(Start));
            result.Start = map[Start];
            queue.Enqueue(Start);
            while (queue.Count > 0)
            {
                int q = queue.Dequeue();
                foreach (char a in Alphabet)
                {
                    int p = Next(q, a);
                    if (p < 0) continue;
                    if (!map.ContainsKey(p))
                    {
                        map[p] = result.AddState(IsAccepting(p));
                        queue.Enqueue(p);
                    }
                    result._delta[(map[q], a)] = map[p];
                }
            }
            return result;
        }

        public Dfa WithAlphabet(Alphabet alphabet)
        {
            if (!Alphabet.All(alphabet.Contains))
                throw new ArgumentException("The new alphabet must contain the old one.");
            var copy = new Dfa(alphabet) { StateCount = StateCount, Start = Start };
            foreach (int f in _accepting) copy._accepting.Add(f);
            foreach (var kv in _delta) copy._delta[kv.Key] = kv.Value;
            return copy;
        }

        public Dfa Clone() => WithAlphabet(Alphabet);

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"alphabet: {new string(Alphabet.ToArray())}");
            sb.AppendLine($"start: q{Start}");
            sb.AppendLine("accept: " + string.Join(" ", _accepting.OrderBy(x => x).Select(x => "q" + x)));
            foreach (var t in Transitions.OrderBy(t => t.from).ThenBy(t => t.symbol))
                sb.AppendLine($"q{t.from} {t.symbol} q{t.to}");
            return sb.ToString();
        }

        private void CheckState(int q)
        {
            if (q < 0 || q >= StateCount)
                throw new ArgumentOutOfRangeException(nameof(q), $"No state {q} (the DFA has {StateCount}).");
        }
    }
}
