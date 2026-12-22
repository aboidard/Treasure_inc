using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The gauge of the boat, during a game of the mine (object "Cargo" of the prefab Match3Panel): the boat it takes to
/// bring everything home, its load and what it can carry. The bar changes color when the next, dearer boat is close.
/// The boats come from the server with the start of the game (MineCargoAPI); without them the gauge is hidden.
/// </summary>
public class MineCargoGauge : MonoBehaviour
{
    /// <summary>From this part of the load of a boat on, the player is warned that the next one is close.</summary>
    private const float warningFrom = 0.85f;

    public MineBoatView boat;
    public RectTransform fill;
    public Image fillImage;
    public Text label;
    public Color calm = new Color(0.25f, 0.5f, 0.8f);
    public Color warning = new Color(0.9f, 0.5f, 0.1f);

    private MineCargoAPI cargo;
    private int current;
    private float pulseUntil;

    /// <summary>A new game: the bag is empty. cargo is null when the server does not tell the boats.</summary>
    public void Begin(MineCargoAPI cargo)
    {
        this.cargo = cargo != null && cargo.boats != null && cargo.boats.Count > 0 ? cargo : null;
        gameObject.SetActive(this.cargo != null);
        if (this.cargo == null) return;
        current = -1;
        pulseUntil = 0f;
        boat.transform.localScale = Vector3.one;
        SetLoot(0, 0);
    }

    /// <summary>Shows what is in the bag; returns the new boat when a bigger one is now needed, otherwise null.</summary>
    public string SetLoot(int materials, int chests)
    {
        if (cargo == null) return null;
        int load = materials + chests * cargo.itemLoad;
        int needed = cargo.BoatFor(load);
        bool bigger = current >= 0 && needed > current;
        MineBoatAPI now = cargo.boats[needed];
        if (needed != current)
        {
            current = needed;
            boat.Show(now.name);
        }
        string name = L.T("mine.boat." + now.name);
        name = name.Substring(0, 1).ToUpper() + name.Substring(1);
        label.text = name + "   " + load + (now.maxLoad.HasValue ? " / " + now.maxLoad.Value : "");
        // the last boat has no limit: its bar stays full
        float ratio = now.maxLoad.HasValue ? Mathf.Clamp01((float)load / Mathf.Max(1, now.maxLoad.Value)) : 1f;
        fill.anchorMax = new Vector2(ratio, 1f);
        fillImage.color = now.maxLoad.HasValue && ratio >= warningFrom ? warning : calm;
        if (!bigger) return null;
        pulseUntil = Time.time + 0.5f;
        return now.name;
    }

    /// <summary>The boat swells for a moment when it changes.</summary>
    private void Update()
    {
        float left = pulseUntil - Time.time;
        float scale = left > 0f ? 1f + 0.45f * Mathf.Sin(left / 0.5f * Mathf.PI) : 1f;
        boat.transform.localScale = new Vector3(scale, scale, 1f);
    }

    // ---------------------------------------------------------------- the layout built by code

    /// <summary>The layout when the prefab is missing; also the starting point of the one of the prefab.</summary>
    public static MineCargoGauge Build(RectTransform root, Text model)
    {
        MineCargoGauge gauge = root.gameObject.AddComponent<MineCargoGauge>();
        RectTransform bar = UIBuilder.Child("Bar", root, new Vector2(0.15f, 0.12f), new Vector2(1f, 0.72f));
        UIBuilder.Image(bar, null, new Color(0f, 0f, 0f, 0.7f), false);
        gauge.fill = UIBuilder.Child("Fill", bar, Vector2.zero, Vector2.one);
        gauge.fillImage = UIBuilder.Image(gauge.fill, null, gauge.calm, false);
        gauge.label = UIBuilder.Text(UIBuilder.Child("Text", bar, Vector2.zero, Vector2.one), model, "", 40, TextAnchor.MiddleCenter);
        gauge.label.color = Color.white;
        gauge.boat = BuildBoat(UIBuilder.Child("Boat", root, new Vector2(0.07f, 0f), Vector2.zero, new Vector2(128f, 128f)));
        return gauge;
    }

    /// <summary>A boat on its place, without its drawings (they are in the prefab).</summary>
    public static MineBoatView BuildBoat(RectTransform root)
    {
        root.pivot = new Vector2(0.5f, 0f);
        MineBoatView view = root.gameObject.AddComponent<MineBoatView>();
        RectTransform picture = UIBuilder.Child("Image", root, Vector2.zero, Vector2.one);
        picture.pivot = new Vector2(0.5f, 0f);
        view.image = UIBuilder.Image(picture, null, Color.white, false);
        view.image.preserveAspect = true;
        view.image.enabled = false;
        return view;
    }
}
