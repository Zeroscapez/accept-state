using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AcceptState.Validator
{
    public sealed class DistinguishabilityTable
    {
        private readonly Dictionary<(int, int), (char? symbol, int p, int q)> _marks =
            new Dictionary<(int, int), (char? symbol, int p, int q)>();

        private readonly Dfa _dfa;

        public DistinguishabilityTable(Dfa dfa)
        {
            if (!dfa.IsComplete)
                throw new ArgumentException("Table-filling needs a complete DFA; call Complete() first.");
            _dfa = dfa;
            Fill();
        }

        public int Rounds { get; private set; }

        public bool AreDistinguishable(int p, int q) => p != q && _marks.ContainsKey(Key(p, q));

        public bool AreEquivalent(int p, int q) => !AreDistinguishable(p, q);

        public string Witness(int p, int q)
        {
            if (!AreDistinguishable(p, q)) return null;
            var sb = new StringBuilder();
            var pair = Key(p, q);
            while (true)
            {
                var mark = _marks[pair];
                if (mark.symbol == null) return sb.ToString();
                sb.Append(mark.symbol.Value);
                pair = Key(mark.p, mark.q);
            }
        }

        private void Fill()
        {
            int n = _dfa.StateCount;

            for (int p = 0; p < n; p++)
                for (int q = p + 1; q < n; q++)
                    if (_dfa.IsAccepting(p) != _dfa.IsAccepting(q))
                        _marks[(p, q)] = (null, p, q);
            Rounds = 0;

            while (true)
            {
                var newMarks = new List<((int, int) pair, (char?, int, int) mark)>();
                for (int p = 0; p < n; p++)
                    for (int q = p + 1; q < n; q++)
                    {
                        if (_marks.ContainsKey((p, q))) continue;
                        foreach (char a in _dfa.Alphabet)
                        {
                            int pa = _dfa.Next(p, a), qa = _dfa.Next(q, a);
                            if (pa != qa && _marks.ContainsKey(Key(pa, qa)))
                            {
                                newMarks.Add(((p, q), (a, pa, qa)));
                                break;
                            }
                        }
                    }
                if (newMarks.Count == 0) break;
                foreach (var (pair, mark) in newMarks) _marks[pair] = mark;
                Rounds++;
            }
        }

        private static (int, int) Key(int p, int q) => p < q ? (p, q) : (q, p);
    }

    public static class Minimizer
    {
        public static Dfa Minimize(Dfa dfa)
        {
            Dfa d = dfa.Complete().RemoveUnreachable();
            var table = new DistinguishabilityTable(d);

            var rep = new int[d.StateCount];
            for (int q = 0; q < d.StateCount; q++)
            {
                rep[q] = q;
                for (int p = 0; p < q; p++)
                    if (table.AreEquivalent(p, q)) { rep[q] = rep[p]; break; }
            }

            var blockId = new Dictionary<int, int>();
            var min = new Dfa(d.Alphabet);
            foreach (int r in rep.Distinct().OrderBy(x => x))
                blockId[r] = min.AddState(d.IsAccepting(r));
            min.Start = blockId[rep[d.Start]];
            foreach (var r in blockId.Keys)
                foreach (char a in d.Alphabet)
                    min.AddTransition(blockId[r], a, blockId[rep[d.Next(r, a)]]);

            return min.RemoveUnreachable();
        }
    }

    public sealed class EquivalenceResult
    {
        public bool Equivalent { get; internal set; }

        public string Counterexample { get; internal set; }

        public bool FirstAccepts { get; internal set; }
    }

    public static class Equivalence
    {
        public static EquivalenceResult Check(Dfa a, Dfa b)
        {
            if (a.Start < 0 || b.Start < 0)
                throw new ArgumentException("Both DFAs need a start state.");

            Alphabet sigma = a.Alphabet.Union(b.Alphabet);
            Dfa ca = a.WithAlphabet(sigma).Complete();
            Dfa cb = b.WithAlphabet(sigma).Complete();

            var union = new Dfa(sigma);
            for (int q = 0; q < ca.StateCount; q++) union.AddState(ca.IsAccepting(q));
            int offset = union.StateCount;
            for (int q = 0; q < cb.StateCount; q++) union.AddState(cb.IsAccepting(q));
            foreach (var t in ca.Transitions) union.AddTransition(t.from, t.symbol, t.to);
            foreach (var t in cb.Transitions) union.AddTransition(t.from + offset, t.symbol, t.to + offset);

            var table = new DistinguishabilityTable(union);
            int sa = ca.Start, sb = cb.Start + offset;
            string w = table.Witness(sa, sb);
            return new EquivalenceResult
            {
                Equivalent = w == null,
                Counterexample = w,
                FirstAccepts = w != null && a.Accepts(w),
            };
        }
    }
}
