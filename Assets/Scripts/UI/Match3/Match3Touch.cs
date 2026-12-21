using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>The touch of the board of the match 3, which is not a button: a press and a release give the swipe.</summary>
public class Match3Touch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public Match3Panel panel;

    public void OnPointerDown(PointerEventData data)
    {
        if (panel != null) panel.Pressed(data);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (panel != null) panel.Released(data);
    }
}
