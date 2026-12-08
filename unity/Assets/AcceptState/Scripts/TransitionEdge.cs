using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AcceptState.Game
{
    public class TransitionEdge : MonoBehaviour, IPointerClickHandler
    {
        private const int Samples = 24;

        public StateNode From { get; private set; }
        public StateNode To { get; private set; }
        public SortedSet<char> Symbols { get; } = new SortedSet<char>();

        private GraphBuilder _graph;
        private LineRenderer _line;
        private LineRenderer _head;
        private TextMeshPro _label;
        private BoxCollider2D _labelCollider;

        public static TransitionEdge Create(GraphBuilder graph, StateNode from, StateNode to)
        {
            var go = new GameObject($"Edge {from.Label}->{to.Label}");
            go.transform.SetParent(graph.transform, false);
            var edge = go.AddComponent<TransitionEdge>();
            edge._graph = graph;
            edge.From = from;
            edge.To = to;

            edge._label = go.AddComponent<TextMeshPro>();
            edge._label.fontSize = 3.5f;
            edge._label.alignment = TextAlignmentOptions.Center;
            edge._label.color = Palette.Ink;
            edge._label.sortingOrder = 6;
            edge._label.rectTransform.sizeDelta = new Vector2(1.2f, 0.45f);
            edge._labelCollider = go.AddComponent<BoxCollider2D>();
            edge._labelCollider.size = new Vector2(0.8f, 0.45f);

            edge._line = Shapes.NewLine(go.transform, "Line", 0.05f, Palette.Edge, 5);
            edge._head = Shapes.NewLine(go.transform, "Head", 0.05f, Palette.Edge, 5);
            return edge;
        }

        public void Highlight(Color? color)
        {
            Color c = color ?? Palette.Edge;
            Shapes.SetColor(_line, c);
            Shapes.SetColor(_head, c);
            _label.color = color ?? Palette.Ink;
        }

        public void Refresh()
        {
            _label.text = string.Join(",", Symbols);
            _labelCollider.size = new Vector2(0.25f + 0.25f * Mathf.Max(1, _label.text.Length), 0.45f);

            Vector3[] pts = From == To ? LoopPoints() : ArcPoints();
            _line.positionCount = pts.Length;
            _line.SetPositions(pts);

            Vector3 end = pts[pts.Length - 1];
            Vector3 dir = (end - pts[pts.Length - 3]).normalized;
            Vector3 n = new Vector3(-dir.y, dir.x, 0f);
            _head.positionCount = 3;
            _head.SetPositions(new[] { end - dir * 0.22f + n * 0.12f, end, end - dir * 0.22f - n * 0.12f });
        }

        private Vector3[] LoopPoints()
        {
            const float r = 0.32f;
            Vector3 c = From.transform.position + Vector3.up * (StateNode.Radius + r * 0.5f);
            var pts = new Vector3[Samples];
            for (int i = 0; i < Samples; i++)
            {
                float deg = Mathf.Lerp(-30f, 210f, i / (Samples - 1f));
                float rad = deg * Mathf.Deg2Rad;
                pts[i] = c + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * r;
            }
            transform.position = c + Vector3.up * (r + 0.22f);
            return pts;
        }

        private Vector3[] ArcPoints()
        {
            Vector3 a = From.transform.position, b = To.transform.position;
            Vector3 dir = (b - a).normalized;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);
            float bend = _graph.FindEdge(To, From) != null ? 0.55f : 0f;
            Vector3 control = (a + b) * 0.5f + perp * bend;

            Vector3 start = a + (control - a).normalized * StateNode.Radius;
            Vector3 end = b + (control - b).normalized * StateNode.Radius;
            var pts = new Vector3[Samples];
            for (int i = 0; i < Samples; i++)
            {
                float t = i / (Samples - 1f);
                pts[i] = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * control + t * t * end;
            }
            Vector3 mid = 0.25f * start + 0.5f * control + 0.25f * end;
            transform.position = mid + perp * 0.25f;
            return pts;
        }

        public bool Touches(StateNode node) => From == node || To == node;

        public override string ToString() =>
            $"{From.Label} --{string.Join(",", Symbols.Select(c => c.ToString()))}--> {To.Label}";

        public void OnPointerClick(PointerEventData e) => _graph.OnEdgeClick(this, e);
    }
}
