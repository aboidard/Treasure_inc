using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>The touch of the board of the match 3, which is not a button: the finger drags a row or a column.</summary>
public class Match3Touch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    public Match3Panel panel;

    public void OnPointerDown(PointerEventData data)
    {
        if (panel != null) panel.Pressed(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (panel != null) panel.Dragged(data);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (panel != null) panel.Released(data);
    }
}
