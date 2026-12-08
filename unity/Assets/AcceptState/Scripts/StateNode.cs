using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AcceptState.Game
{
    public class StateNode : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerClickHandler
    {
        public const float Radius = 0.5f;

        public int Id { get; private set; }
        public string Label => "q" + Id;
        public bool IsStart { get; private set; }
        public bool IsAccept { get; private set; }

        private GraphBuilder _graph;
        private SpriteRenderer _outline;
        private SpriteRenderer _fill;
        private SpriteRenderer _acceptRing;
        private LineRenderer _startArrow;

        public static StateNode Create(GraphBuilder graph, int id, Vector2 position)
        {
            var go = new GameObject("State q" + id);
            go.transform.SetParent(graph.transform, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var node = go.AddComponent<StateNode>();
            node._graph = graph;
            node.Id = id;

            node._outline = go.AddComponent<SpriteRenderer>();
            node._outline.sprite = Shapes.Disc;
            node._outline.color = Palette.Ink;
            node._outline.sortingOrder = 10;
            go.transform.localScale = Vector3.one * (2f * Radius);

            node._fill = Child(go.transform, "Fill", Shapes.Disc, Palette.StateFill, 11, 0.9f);
            node._acceptRing = Child(go.transform, "AcceptRing", Shapes.Ring(0.86f), Palette.Ink, 12, 0.75f);
            node._acceptRing.enabled = false;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.AddComponent<TextMeshPro>();
            label.text = node.Label;
            label.fontSize = 4f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Palette.Ink;
            label.sortingOrder = 13;
            label.rectTransform.sizeDelta = new Vector2(1f, 0.5f);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;

            node._startArrow = Shapes.NewLine(go.transform, "StartArrow", 0.06f, Palette.Ink, 9);
            node._startArrow.enabled = false;
            node.RefreshStartArrow();
            return node;
        }

        private static SpriteRenderer Child(Transform parent, string name, Sprite sprite, Color color, int order, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public Vector2 Position => transform.position;

        public void MoveTo(Vector2 p)
        {
            transform.position = new Vector3(p.x, p.y, 0f);
            RefreshStartArrow();
        }

        public void SetStart(bool value)
        {
            IsStart = value;
            _startArrow.enabled = value;
            RefreshStartArrow();
        }

        public void SetAccept(bool value)
        {
            IsAccept = value;
            _acceptRing.enabled = value;
        }

        public void Highlight(Color? color) => _fill.color = color ?? Palette.StateFill;

        private void RefreshStartArrow()
        {
            if (_startArrow == null) return;
            Vector3 tip = transform.position + Vector3.left * Radius;
            Vector3 tail = tip + Vector3.left * 0.7f;
            Vector3 up = new Vector3(-0.18f, 0.12f, 0f), down = new Vector3(-0.18f, -0.12f, 0f);
            _startArrow.positionCount = 5;
            _startArrow.SetPositions(new[] { tail, tip, tip + up, tip, tip + down });
        }

        public void OnPointerDown(PointerEventData e) => _graph.OnNodePointerDown(this, e);
        public void OnDrag(PointerEventData e) => _graph.OnNodeDrag(this, e);
        public void OnPointerUp(PointerEventData e) => _graph.OnNodePointerUp(this, e);
        public void OnPointerClick(PointerEventData e) => _graph.OnNodeClick(this, e);
    }
}
