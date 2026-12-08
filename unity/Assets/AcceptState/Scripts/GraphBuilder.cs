using System;
using System.Collections.Generic;
using System.Linq;
using AcceptState.Validator;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AcceptState.Game
{
    public class GraphBuilder : MonoBehaviour
    {
        public EditorTool Tool { get; set; } = EditorTool.AddState;
        public char CurrentSymbol { get; set; }
        public string Alphabet { get; private set; } = "01";

        public const char Epsilon = 'ε';

        public bool Nondeterministic { get; set; }

        public bool ReadOnly { get; set; }

        public bool Locked { get; set; }

        public event Action<string> StatusChanged;

        public IReadOnlyList<StateNode> Nodes => _nodes;
        public IReadOnlyList<TransitionEdge> Edges => _edges;

        private readonly List<StateNode> _nodes = new List<StateNode>();
        private readonly List<TransitionEdge> _edges = new List<TransitionEdge>();
        private int _nextId;
        private LineRenderer _preview;
        private Camera _camera;

        public void Init(string alphabet, Camera cam)
        {
            Alphabet = alphabet;
            CurrentSymbol = alphabet[0];
            _camera = cam;
            _preview = Shapes.NewLine(transform, "ConnectPreview", 0.04f, Palette.Active, 20);
            _preview.enabled = false;
        }

        public StateNode AddNode(Vector2 position)
        {
            var node = StateNode.Create(this, _nextId++, position);
            _nodes.Add(node);
            if (_nodes.Count == 1) node.SetStart(true);
            Status($"Added {node.Label}.");
            return node;
        }

        public void AddTransitionDirect(StateNode from, StateNode to, char a)
        {
            TransitionEdge edge = FindEdge(from, to);
            if (edge == null)
            {
                edge = TransitionEdge.Create(this, from, to);
                _edges.Add(edge);
            }
            edge.Symbols.Add(a);
            edge.Refresh();
        }

        public void RemoveNode(StateNode node)
        {
            foreach (var e in _edges.Where(e => e.Touches(node)).ToList()) DestroyEdge(e);
            _nodes.Remove(node);
            Destroy(node.gameObject);
            RefreshAllEdges();
            Status($"Deleted {node.Label}.");
        }

        public void SetStart(StateNode node)
        {
            foreach (var n in _nodes) n.SetStart(n == node);
            Status($"{node.Label} is now the start state.");
        }

        public void ToggleAccept(StateNode node)
        {
            node.SetAccept(!node.IsAccept);
            Status(node.IsAccept ? $"{node.Label} now accepts." : $"{node.Label} no longer accepts.");
        }

        public void ToggleTransition(StateNode from, StateNode to, char a)
        {
            if (Nondeterministic)
            {
                TransitionEdge same = FindEdge(from, to);
                if (same != null && same.Symbols.Contains(a))
                {
                    RemoveSymbol(same, a);
                    Status($"Removed {from.Label} --{a}--> {to.Label}.");
                }
                else
                {
                    AddTransitionDirect(from, to, a);
                    RefreshAllEdges();
                    Status($"Added {from.Label} --{a}--> {to.Label}.");
                }
                return;
            }

            TransitionEdge existing = EdgeOn(from, a);
            if (existing != null && existing.To == to)
            {
                RemoveSymbol(existing, a);
                Status($"Removed {from.Label} --{a}--> {to.Label}.");
                return;
            }
            string moved = existing != null ? $" (moved from {existing.To.Label})" : "";
            if (existing != null) RemoveSymbol(existing, a);

            TransitionEdge edge = FindEdge(from, to);
            if (edge == null)
            {
                edge = TransitionEdge.Create(this, from, to);
                _edges.Add(edge);
            }
            edge.Symbols.Add(a);
            RefreshAllEdges();
            Status($"Added {from.Label} --{a}--> {to.Label}{moved}.");
        }

        public void RemoveEdge(TransitionEdge edge)
        {
            DestroyEdge(edge);
            RefreshAllEdges();
            Status($"Deleted {edge}.");
        }

        public void Clear()
        {
            foreach (var e in _edges) Destroy(e.gameObject);
            foreach (var n in _nodes) Destroy(n.gameObject);
            _edges.Clear();
            _nodes.Clear();
            _nextId = 0;
            Status("Cleared the board.");
        }

        private void RemoveSymbol(TransitionEdge edge, char a)
        {
            edge.Symbols.Remove(a);
            if (edge.Symbols.Count == 0) DestroyEdge(edge);
            RefreshAllEdges();
        }

        private void DestroyEdge(TransitionEdge edge)
        {
            _edges.Remove(edge);
            Destroy(edge.gameObject);
        }

        private void RefreshAllEdges()
        {
            foreach (var e in _edges) e.Refresh();
        }

        public TransitionEdge FindEdge(StateNode from, StateNode to) =>
            _edges.FirstOrDefault(e => e.From == from && e.To == to);

        public TransitionEdge EdgeOn(StateNode from, char a) =>
            _edges.FirstOrDefault(e => e.From == from && e.Symbols.Contains(a));

        public IEnumerable<TransitionEdge> EdgesOn(ICollection<StateNode> from, char a) =>
            _edges.Where(e => from.Contains(e.From) && e.Symbols.Contains(a));

        public StateNode StartNode => _nodes.FirstOrDefault(n => n.IsStart);

        public Dfa BuildDfa(out Dictionary<StateNode, int> ids)
        {
            var dfa = new Dfa(Alphabet);
            ids = new Dictionary<StateNode, int>();
            foreach (var n in _nodes) ids[n] = dfa.AddState(n.IsAccept);
            StateNode start = StartNode;
            if (start != null) dfa.Start = ids[start];
            foreach (var e in _edges)
                foreach (char a in e.Symbols)
                    dfa.AddTransition(ids[e.From], a, ids[e.To]);
            return dfa;
        }

        public Nfa BuildNfa(out Dictionary<StateNode, int> ids)
        {
            var nfa = new Nfa(Alphabet);
            ids = new Dictionary<StateNode, int>();
            foreach (var n in _nodes) ids[n] = nfa.AddState(n.IsAccept);
            StateNode start = StartNode;
            if (start != null) nfa.Start = ids[start];
            foreach (var e in _edges)
                foreach (char a in e.Symbols)
                    nfa.AddTransition(ids[e.From], a == Epsilon ? (char?)null : a, ids[e.To]);
            return nfa;
        }

        public Rect Bounds()
        {
            if (_nodes.Count == 0) return new Rect(-1, -1, 2, 2);
            float minX = _nodes.Min(n => n.Position.x), maxX = _nodes.Max(n => n.Position.x);
            float minY = _nodes.Min(n => n.Position.y), maxY = _nodes.Max(n => n.Position.y);
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        public void OnBoardClick(PointerEventData e)
        {
            if (Locked || ReadOnly || e.button != PointerEventData.InputButton.Left) return;
            if (Tool == EditorTool.AddState) AddNode(World(e.position));
        }

        public void OnNodePointerDown(StateNode node, PointerEventData e)
        {
            if (Locked || ReadOnly || Tool != EditorTool.Connect) return;
            _preview.enabled = true;
            _preview.positionCount = 2;
            _preview.SetPositions(new Vector3[] { node.transform.position, node.transform.position });
        }

        public void OnNodeDrag(StateNode node, PointerEventData e)
        {
            if (Locked) return;
            Vector2 p = World(e.position);
            if (Tool == EditorTool.Move || Tool == EditorTool.AddState)
            {
                node.MoveTo(p);
                RefreshAllEdges();
            }
            else if (Tool == EditorTool.Connect && _preview.enabled)
            {
                _preview.SetPosition(1, new Vector3(p.x, p.y, 0f));
            }
        }

        public void OnNodePointerUp(StateNode from, PointerEventData e)
        {
            if (!_preview.enabled) return;
            _preview.enabled = false;
            if (Locked || Tool != EditorTool.Connect) return;
            GameObject hit = e.pointerCurrentRaycast.gameObject;
            StateNode to = hit != null ? hit.GetComponentInParent<StateNode>() : null;
            if (to != null) ToggleTransition(from, to, CurrentSymbol);
            else Status("Release the arrow on a state.");
        }

        public void OnNodeClick(StateNode node, PointerEventData e)
        {
            if (Locked || ReadOnly || e.dragging) return;
            switch (Tool)
            {
                case EditorTool.SetStart: SetStart(node); break;
                case EditorTool.ToggleAccept: ToggleAccept(node); break;
                case EditorTool.Delete: RemoveNode(node); break;
            }
        }

        public void OnEdgeClick(TransitionEdge edge, PointerEventData e)
        {
            if (Locked || ReadOnly) return;
            if (Tool == EditorTool.Delete) RemoveEdge(edge);
        }

        private Vector2 World(Vector2 screen)
        {
            Vector3 w = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
            return new Vector2(w.x, w.y);
        }

        private void Status(string message) => StatusChanged?.Invoke(message);
    }
}
