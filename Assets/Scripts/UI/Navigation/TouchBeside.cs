using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>On what darkens the screen around a window: a touch on it, and not on the window it holds, closes the window.</summary>
public class TouchBeside : MonoBehaviour, IPointerClickHandler
{
    private Action onTouch;

    public static void Closes(GameObject shade, Action onTouch)
    {
        TouchBeside beside = shade.GetComponent<TouchBeside>();
        if (beside == null) beside = shade.AddComponent<TouchBeside>();
        beside.onTouch = onTouch;
    }

    public void OnPointerClick(PointerEventData touch)
    {
        if (touch.pointerPressRaycast.gameObject == gameObject) onTouch?.Invoke();
    }
}
