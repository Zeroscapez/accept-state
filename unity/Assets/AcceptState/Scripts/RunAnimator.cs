using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AcceptState.Validator;
using UnityEngine;

namespace AcceptState.Game
{
    public class RunAnimator : MonoBehaviour
    {
        public float stepSeconds = 0.45f;

        public bool IsRunning { get; private set; }

        public IEnumerator Run(GraphBuilder graph, string input, Action<int> onStep, Action<bool> onDone)
        {
            IsRunning = true;
            graph.Locked = true;
            float step = stepSeconds;

            StateNode current = graph.StartNode;
            bool accepted = false;
            if (current != null)
            {
                current.Highlight(Palette.Active);
                onStep?.Invoke(0);
                yield return new WaitForSeconds(step);

                bool stuck = false;
                for (int i = 0; i < input.Length; i++)
                {
                    TransitionEdge edge = graph.EdgeOn(current, input[i]);
                    if (edge == null) { stuck = true; break; }

                    edge.Highlight(Palette.Active);
                    yield return new WaitForSeconds(step * 0.5f);
                    current.Highlight(null);
                    current = edge.To;
                    current.Highlight(Palette.Active);
                    onStep?.Invoke(i + 1);
                    yield return new WaitForSeconds(step * 0.5f);
                    edge.Highlight(null);
                }

                accepted = !stuck && current.IsAccept;
                current.Highlight(accepted ? Palette.Accept : Palette.Reject);
                yield return new WaitForSeconds(step * 1.5f);
                current.Highlight(null);
            }

            graph.Locked = false;
            IsRunning = false;
            onDone?.Invoke(accepted);
        }

        public IEnumerator RunNfa(GraphBuilder graph, string input, Action<int> onStep, Action<bool> onDone)
        {
            IsRunning = true;
            graph.Locked = true;
            float step = stepSeconds;

            Nfa nfa = graph.BuildNfa(out Dictionary<StateNode, int> ids);
            var nodeOf = ids.ToDictionary(kv => kv.Value, kv => kv.Key);
            bool accepted = false;

            if (nfa.Start >= 0)
            {
                SortedSet<int> current = nfa.InitialStates();
                Light(current, nodeOf, Palette.Active);
                onStep?.Invoke(0);
                yield return new WaitForSeconds(step);

                for (int i = 0; i < input.Length && current.Count > 0; i++)
                {
                    var from = new HashSet<StateNode>(current.Select(q => nodeOf[q]));
                    var edges = graph.EdgesOn(from, input[i]).ToList();
                    foreach (var e in edges) e.Highlight(Palette.Active);
                    yield return new WaitForSeconds(step * 0.5f);

                    Light(current, nodeOf, null);
                    current = nfa.Step(current, input[i]);
                    Light(current, nodeOf, Palette.Active);
                    onStep?.Invoke(i + 1);
                    yield return new WaitForSeconds(step * 0.5f);
                    foreach (var e in edges) e.Highlight(null);
                }

                accepted = current.Any(nfa.IsAccepting);
                Light(current, nodeOf, accepted ? Palette.Accept : Palette.Reject);
                yield return new WaitForSeconds(step * 1.5f);
                Light(current, nodeOf, null);
            }

            graph.Locked = false;
            IsRunning = false;
            onDone?.Invoke(accepted);
        }

        private static void Light(IEnumerable<int> states, Dictionary<int, StateNode> nodeOf, Color? color)
        {
            foreach (int q in states) nodeOf[q].Highlight(color);
        }
    }
}
