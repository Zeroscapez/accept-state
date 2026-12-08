using UnityEngine;
using UnityEngine.EventSystems;

namespace AcceptState.Game
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class BoardInput : MonoBehaviour, IPointerClickHandler
    {
        public GraphBuilder graph;

        public void OnPointerClick(PointerEventData e)
        {
            if (graph != null && !e.dragging) graph.OnBoardClick(e);
        }
    }
}
