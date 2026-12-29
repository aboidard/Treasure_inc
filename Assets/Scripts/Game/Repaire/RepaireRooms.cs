using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The rooms of the hideout open their screen when they are touched, as the tabs of the bar do. A touch counts only
/// when it reaches the drawing: not on the interface, nor while anything is open, nor during the tutorial or a guide.
/// </summary>
public class RepaireRooms : MonoBehaviour
{
    /// <summary>The numbers are in the prefab: a new one goes at the end.</summary>
    public enum Screen { Showcase, Forge, Mine, Arena, Team, Recruit, Treasure, Stamps }

    [Serializable]
    public class Room
    {
        public Screen screen;
        [Tooltip("In pixels of the drawing, from its top left corner")]
        public Rect area;
    }

    public Room[] rooms;
    [Tooltip("The places of the showcase, in the order of their numbers; same units")]
    public Rect[] places;
    [Tooltip("In pixels of the drawing: farther, the finger slides, it does not touch")]
    public float slide = 14f;

    private Vector2 pressed;
    private bool pressing;

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            pressing = Input.touchCount <= 1 && CanTouch(Input.mousePosition);
            if (pressing) pressed = ToDrawing(Input.mousePosition);
        }
        if (!Input.GetMouseButtonUp(0) || !pressing) return;
        pressing = false;
        Vector2 released = ToDrawing(Input.mousePosition);
        if (Vector2.Distance(pressed, released) <= slide && CanTouch(Input.mousePosition)) Touch(pressed);
    }

    /// <summary>Opens the room at this point of the drawing.</summary>
    public void Touch(Vector2 point)
    {
        foreach (Room room in rooms)
        {
            if (!room.area.Contains(point)) continue;
            // the board is not there: what is behind it
            if (room.screen == Screen.Stamps && !StampsManager.IsKnown) continue;
            Open(room.screen, point);
            return;
        }
    }

    private void Open(Screen screen, Vector2 point)
    {
        switch (screen)
        {
            case Screen.Showcase:
                ShowcasePanel.OpenAt(Array.FindIndex(places, place => place.Contains(point)) + 1);
                break;
            case Screen.Forge:
                Navigation.Open(GameScreen.Forge);
                break;
            case Screen.Mine:
                Navigation.Open(GameScreen.Mine);
                break;
            case Screen.Arena:
                Navigation.Open(GameScreen.Arena);
                break;
            case Screen.Team:
                Navigation.Open(GameScreen.Team);
                break;
            case Screen.Recruit:
                Navigation.Open(GameScreen.Recruit);
                break;
            case Screen.Treasure:
                Navigation.OpenInventory(ItemCategory.Treasure);
                break;
            case Screen.Stamps:
                StampsPanel.Open();
                break;
        }
    }

    private static readonly List<RaycastResult> hits = new List<RaycastResult>();

    private static bool CanTouch(Vector2 position)
    {
        if (TutorialManager.IsRunning || JournalGuide.IsRunning || !Navigation.AtHome) return false;
        if (EventSystem.current == null) return false;
        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
        return hits.Count == 0;
    }

    /// <summary>The point of the drawing under a point of the screen, in its pixels, from its top left corner.</summary>
    private Vector2 ToDrawing(Vector2 position)
    {
        Vector3 point = transform.InverseTransformPoint(Camera.main.ScreenToWorldPoint(position)) / Repaire.Pixel;
        return new Vector2(point.x, -point.y);
    }
}
