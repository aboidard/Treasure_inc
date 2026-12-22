using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The boat of the way back from the mine, seen from the side, on the water: two pictures that take turns. There are two
/// drawings for the four boats of the bill (Assets/import/vehicles_fullsheet): the rowboat has its own, the others are
/// the sailing boat, bigger and bigger. The place and the biggest size are those of the prefab.
/// </summary>
public class MineBoatView : MonoBehaviour
{
    private const float frameSeconds = 0.45f;

    [Tooltip("Its size is the one of the biggest boat; the others are drawn smaller, from its pivot")]
    public Image image;
    [Tooltip("vehicles_fullsheet_18 and _19")]
    public Sprite[] rowboat;
    [Tooltip("vehicles_fullsheet_20 and _21")]
    public Sprite[] sailboat;

    private Sprite[] frames;
    private float shownAt;

    /// <param name="boat">"rowboat", "sloop", "brig" or "galleon", as the server names it</param>
    public void Show(string boat)
    {
        frames = boat == "rowboat" ? rowboat : sailboat;
        shownAt = Time.unscaledTime;
        bool known = frames != null && frames.Length > 0 && frames[0] != null;
        image.enabled = known;
        if (!known) return;
        image.sprite = frames[0];
        float scale = Scale(boat);
        image.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    private static float Scale(string boat)
    {
        switch (boat)
        {
            case "rowboat": return 0.65f;
            case "sloop": return 0.65f;
            case "brig": return 0.82f;
            default: return 1f;
        }
    }

    private void Update()
    {
        if (frames == null || frames.Length < 2 || !image.enabled) return;
        image.sprite = frames[Mathf.FloorToInt((Time.unscaledTime - shownAt) / frameSeconds) % frames.Length];
    }
}
