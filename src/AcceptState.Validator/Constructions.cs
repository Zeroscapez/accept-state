using System;
using System.Collections.Generic;
using System.Linq;

namespace AcceptState.Validator
{
    public static class Thompson
    {
        public static Nfa Build(RegexNode regex, IEnumerable<char> alphabet)
        {
            var sigma = new Alphabet(alphabet);
            foreach (char c in regex.Symbols())
                if (!sigma.Contains(c))
                    throw new ArgumentException($"The expression uses '{c}', which is not in {sigma}.");

            var nfa = new Nfa(sigma);
            var (start, accept) = Fragment(nfa, regex);
            nfa.Start = start;
            nfa.SetAccepting(accept, true);
            return nfa;
        }

        private static (int start, int accept) Fragment(Nfa nfa, RegexNode e)
        {
            switch (e)
            {
                case SymbolNode s:
                {
                    int i = nfa.AddState(), f = nfa.AddState();
                    nfa.AddTransition(i, s.Symbol, f);
                    return (i, f);
                }
                case EpsilonNode _:
                {
                    int i = nfa.AddState(), f = nfa.AddState();
                    nfa.AddEpsilon(i, f);
                    return (i, f);
                }
                case EmptyNode _:
                {
                    int i = nfa.AddState(), f = nfa.AddState();
                    return (i, f);
                }
                case UnionNode u:
                {
                    int i = nfa.AddState();
                    var l = Fragment(nfa, u.Left);
                    var r = Fragment(nfa, u.Right);
                    int f = nfa.AddState();
                    nfa.AddEpsilon(i, l.start);
                    nfa.AddEpsilon(i, r.start);
                    nfa.AddEpsilon(l.accept, f);
                    nfa.AddEpsilon(r.accept, f);
                    return (i, f);
                }
                case ConcatNode c:
                {
                    var l = Fragment(nfa, c.Left);
                    var r = Fragment(nfa, c.Right);
                    nfa.AddEpsilon(l.accept, r.start);
                    return (l.start, r.accept);
                }
                case StarNode st:
                {
                    int i = nfa.AddState();
                    var inner = Fragment(nfa, st.Inner);
                    int f = nfa.AddState();
                    nfa.AddEpsilon(i, inner.start);
                    nfa.AddEpsilon(i, f);
                    nfa.AddEpsilon(inner.accept, inner.start);
                    nfa.AddEpsilon(inner.accept, f);
                    return (i, f);
                }
                default:
                    throw new ArgumentException($"Unknown regex node {e.GetType().Name}.");
            }
        }
    }

    public static class SubsetConstruction
    {
        public static Dfa ToDfa(Nfa nfa) => ToDfa(nfa, out _);

        public static Dfa ToDfa(Nfa nfa, out List<SortedSet<int>> subsets)
        {
            if (nfa.Start < 0) throw new InvalidOperationException("The NFA has no start state.");

            var dfa = new Dfa(nfa.Alphabet);
            var sets = new List<SortedSet<int>>();
            var index = new Dictionary<string, int>();
            var queue = new Queue<SortedSet<int>>();

            int StateFor(SortedSet<int> set)
            {
                string key = string.Join(",", set);
                if (index.TryGetValue(key, out int id)) return id;
                id = dfa.AddState(set.Any(nfa.IsAccepting));
                index[key] = id;
                sets.Add(set);
                queue.Enqueue(set);
                return id;
            }

            dfa.Start = StateFor(nfa.InitialStates());
            while (queue.Count > 0)
            {
                SortedSet<int> s = queue.Dequeue();
                int from = index[string.Join(",", s)];
                foreach (char a in nfa.Alphabet)
                    dfa.AddTransition(from, a, StateFor(nfa.Step(s, a)));
            }
            subsets = sets;
            return dfa;
        }

        public static Dfa ToDfa(RegexNode regex, IEnumerable<char> alphabet) =>
            ToDfa(Thompson.Build(regex, alphabet));
    }
}
