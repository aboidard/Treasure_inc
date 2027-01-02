using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The gauge of the carts, during a game of the mine (object "Cargo" of the prefab Match3Panel): how many it takes to
/// bring everything up, their load and what they can carry. The bar changes color when one more, which costs, is close.
/// The sizes come from the server with the start of the game (MineCargoAPI, which calls them boats); without them the
/// gauge is hidden.
/// </summary>
public class MineCargoGauge : MonoBehaviour
{
    /// <summary>From this part of the load on, the player is warned that the next cart is close.</summary>
    private const float warningFrom = 0.85f;

    /// <summary>Under this part of what the last cart carries, it is drawn empty.</summary>
    private const float emptyUnder = 0.4f;

    public MineConvoyView convoy;
    public RectTransform fill;
    public Image fillImage;
    public Text label;
    public Color calm = new Color(0.25f, 0.5f, 0.8f);
    public Color warning = new Color(0.9f, 0.5f, 0.1f);

    private MineCargoAPI cargo;
    private int current;
    private float pulseUntil;

    /// <summary>A new game: the bag is empty. cargo is null when the server does not tell the sizes.</summary>
    public void Begin(MineCargoAPI cargo)
    {
        this.cargo = cargo != null && cargo.boats != null && cargo.boats.Count > 0 ? cargo : null;
        gameObject.SetActive(this.cargo != null);
        if (this.cargo == null) return;
        current = -1;
        pulseUntil = 0f;
        SetLoot(0, 0);
    }

    /// <summary>Shows what is in the bag; returns the new size when one more cart is now needed, otherwise null.</summary>
    public string SetLoot(int materials, int chests)
    {
        if (cargo == null) return null;
        int load = materials + chests * cargo.itemLoad;
        int needed = cargo.BoatFor(load);
        bool bigger = current >= 0 && needed > current;
        MineBoatAPI now = cargo.boats[needed];
        current = needed;
        // what the last cart carries starts where the others are full
        int before = needed > 0 ? cargo.boats[needed - 1].maxLoad ?? 0 : 0;
        int room = now.maxLoad.HasValue ? now.maxLoad.Value - before : Mathf.Max(1, before / 2);
        convoy.Show(MineConvoyView.Count(now.name), load - before < room * emptyUnder);
        label.text = MineConvoyView.Name(now.name) + "   " + load + (now.maxLoad.HasValue ? " / " + now.maxLoad.Value : "");
        // the last size has no limit: its bar stays full
        float ratio = now.maxLoad.HasValue ? Mathf.Clamp01((float)load / Mathf.Max(1, now.maxLoad.Value)) : 1f;
        fill.anchorMax = new Vector2(ratio, 1f);
        fillImage.color = now.maxLoad.HasValue && ratio >= warningFrom ? warning : calm;
        if (!bigger) return null;
        pulseUntil = Time.time + 0.5f;
        return now.name;
    }

    /// <summary>The cart that was just added swells for a moment.</summary>
    private void Update()
    {
        float left = pulseUntil - Time.time;
        float scale = left > 0f ? 1f + 0.45f * Mathf.Sin(left / 0.5f * Mathf.PI) : 1f;
        for (int i = 0; i < convoy.carts.Length; i++)
        {
            bool added = cargo != null && current >= 0 && i == MineConvoyView.Count(cargo.boats[current].name) - 1;
            convoy.carts[i].transform.localScale = added ? new Vector3(scale, scale, 1f) : Vector3.one;
        }
    }

    // ---------------------------------------------------------------- the layout built by code

    /// <summary>The layout when the prefab is missing; also the starting point of the one of the prefab.</summary>
    public static MineCargoGauge Build(RectTransform root, Text model)
    {
        MineCargoGauge gauge = root.gameObject.AddComponent<MineCargoGauge>();
        RectTransform bar = UIBuilder.Child("Bar", root, new Vector2(0.415f, 0.12f), new Vector2(1f, 0.72f));
        UIBuilder.Image(bar, null, new Color(0f, 0f, 0f, 0.7f), false);
        gauge.fill = UIBuilder.Child("Fill", bar, Vector2.zero, Vector2.one);
        gauge.fillImage = UIBuilder.Image(gauge.fill, null, gauge.calm, false);
        gauge.label = UIBuilder.Text(UIBuilder.Child("Text", bar, Vector2.zero, Vector2.one), model, "", 40, TextAnchor.MiddleCenter);
        gauge.label.color = Color.white;
        // two units for a pixel of the drawings
        gauge.convoy = MineConvoyView.Build(UIBuilder.Child("Carts", root, Vector2.zero, new Vector2(0.4f, 1f)), new Vector2(96f, 82f), 101f, 50f);
        return gauge;
    }
}
