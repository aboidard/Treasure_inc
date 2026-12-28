using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The rooms of the hideout open their screen when they are touched, as the buttons of the menu do. A touch counts only
/// when it reaches the drawing: not on the interface, nor while a panel is open, nor during the tutorial or a guide.
/// </summary>
public class RepaireRooms : MonoBehaviour
{
    public enum Screen { Showcase, Forge, Mine, Arena, Team, Recruit }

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
                ForgePanel.instance.OpenForge();
                break;
            case Screen.Mine:
                Match3Panel.instance.Choose();
                break;
            case Screen.Arena:
                if (ArenaManager.IsOpen && ArenaPanel.instance != null) ArenaPanel.instance.OpenArena();
                break;
            case Screen.Team:
                TeamPanel.instance.OpenTeam();
                break;
            case Screen.Recruit:
                RecruitPanel.instance.OpenRecruit();
                break;
        }
    }

    private static readonly List<RaycastResult> hits = new List<RaycastResult>();

    private static bool CanTouch(Vector2 position)
    {
        if (TutorialManager.IsRunning || JournalGuide.IsRunning || UIManager.instance == null) return false;
        foreach (Panel panel in UIManager.instance.panels)
        {
            if (panel != null && panel.IsShown) return false;
        }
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
