using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The hideout of the company, behind the interface of the main scene: a trophy room, a dormitory, a canteen, a forge,
/// an armory, a treasure room and a mine, where the characters who are not away get on with their lives.
/// <para>
/// Everything is laid out in the prefab Repaire: one hundredth of a unit is a pixel of the drawing, whose top left corner
/// is the origin of the prefab. The code frames it (Frame), gives the posts their characters (RepairePost) and is the only
/// clock of what moves (RepaireLoop...).
/// </para>
/// </summary>
public class Repaire : MonoBehaviour
{
    /// <summary>The size of a pixel of the drawing, in the units of the prefab.</summary>
    public const float Pixel = 0.01f;
    /// <summary>All the movements start again after this many ticks.</summary>
    public const int Loop = 48;
    private const float tickSeconds = 0.12f;

    public static Repaire instance;

    [Header("Framing, in pixels of the drawing")]
    [Tooltip("The width that fills the screen")]
    public float width = 428f;
    [Tooltip("What touches the top of the menu")]
    public float floor = 832f;
    [Tooltip("What must stay below the top of the screen (HUD) when the screen is short")]
    public float top = 88f;
    [Tooltip("Of the scene; found by their names when empty")]
    public RectTransform menu;
    public RectTransform hud;

    [Header("Characters")]
    public RepaireCrew crew;
    [Tooltip("In the order they are filled")]
    public RepairePost[] posts;

    private Camera view;
    private RepaireMover[] movers;
    private int tick;
    private float nextTick;

    private void Awake()
    {
        instance = this;
        movers = GetComponentsInChildren<RepaireMover>(true);
        foreach (RepairePost post in posts) post.Clear();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Start()
    {
        view = Camera.main;
        if (menu == null) menu = FindRect("MenuPanel");
        if (hud == null) hud = FindRect("HUDPanel");
        Frame();
        foreach (RepaireMover mover in movers) mover.Tick(tick);
    }

    private static RectTransform FindRect(string name)
    {
        GameObject found = GameObject.Find(name);
        return found != null ? found.GetComponent<RectTransform>() : null;
    }

    /// <summary>True while something hides the whole screen: nothing moves behind it.</summary>
    private static bool IsHidden => Match3Panel.IsOpen || SummonAnimation.IsPlaying;

    private void Update()
    {
        if (Time.unscaledTime < nextTick || IsHidden) return;
        nextTick = Time.unscaledTime + tickSeconds;
        tick = (tick + 1) % Loop;
        Frame();
        UpdateCrew();
        foreach (RepaireMover mover in movers) mover.Tick(tick);
    }

    // ---- the framing

    private static readonly Vector3[] corners = new Vector3[4];

    /// <summary>
    /// The floor of the mine touches the top of the menu and the drawing fills the width of the screen; on a short screen it
    /// is smaller, so that all of it stays between the menu and the top of the screen. The camera is moved, not the drawing.
    /// </summary>
    public void Frame()
    {
        if (view == null) return;
        float screenWidth = view.pixelWidth;
        float screenHeight = view.pixelHeight;
        if (screenWidth <= 0f || screenHeight <= 0f) return;
        float menuTop = Edge(menu, 1, screenHeight * 0.1f);
        float hudBottom = Edge(hud, 0, screenHeight * 0.92f);
        float scale = screenWidth / width;
        if (hudBottom > menuTop) scale = Mathf.Min(scale, (hudBottom - menuTop) / (floor - top));

        Vector3 origin = transform.position;
        float x = origin.x + width / 2f * Pixel;
        float y = origin.y + ((screenHeight / 2f - menuTop) / scale - floor) * Pixel;
        view.orthographicSize = screenHeight / 2f / scale * Pixel;
        view.transform.position = new Vector3(x, y, view.transform.position.z);
    }

    /// <summary>The height on the screen of a corner of the interface.</summary>
    private static float Edge(RectTransform rect, int corner, float missing)
    {
        if (rect == null) return missing;
        rect.GetWorldCorners(corners);
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(camera, corners[corner]).y;
    }

    // ---- the characters at their posts

    /// <summary>The characters who are home, shown or not: one who comes back takes the first free post.</summary>
    private readonly HashSet<int> home = new HashSet<int>();
    private readonly List<int> arrivals = new List<int>();
    private bool filled;
    /// <summary>The list of the last tick: the server gives another one, maybe without some of them.</summary>
    private List<GameCharacter> lastCrew;

    private void UpdateCrew()
    {
        CharacterManager manager = CharacterManager.Instance;
        if (!manager.loaded) return;
        foreach (RepairePost post in posts)
        {
            if (post.Character != 0 && !IsHome(manager, post.Character)) post.Clear();
        }
        arrivals.Clear();
        List<GameCharacter> characters = manager.characters;
        if (characters != lastCrew)
        {
            lastCrew = characters;
            home.RemoveWhere(num => !IsHome(manager, num));
        }
        for (int i = 0; i < characters.Count; i++)
        {
            int num = characters[i].num;
            if (!characters[i].IsAvailable) home.Remove(num);
            else if (home.Add(num)) arrivals.Add(num);
        }
        if (!filled && characters.Count > 0)
        {
            // another crew at each game: who is where, and who is not seen when they are many
            filled = true;
            for (int i = arrivals.Count - 1; i > 0; i--)
            {
                int other = Random.Range(0, i + 1);
                (arrivals[i], arrivals[other]) = (arrivals[other], arrivals[i]);
            }
        }
        foreach (int num in arrivals) Settle(num);
    }

    private static bool IsHome(CharacterManager manager, int num)
    {
        List<GameCharacter> characters = manager.characters;
        for (int i = 0; i < characters.Count; i++)
        {
            if (characters[i].num == num) return characters[i].IsAvailable;
        }
        return false;
    }

    /// <summary>The character takes the first free post; without one, or without a picture, they are not shown.</summary>
    private void Settle(int num)
    {
        Sprite portrait = CharacterArt.Portrait(num);
        if (portrait == null)
        {
            // the pictures are not known yet: at the next tick
            home.Remove(num);
            return;
        }
        foreach (RepairePost post in posts)
        {
            if (post.Character != 0) continue;
            post.Settle(num, portrait, crew != null ? crew.Find(portrait) : null);
            return;
        }
    }
}
