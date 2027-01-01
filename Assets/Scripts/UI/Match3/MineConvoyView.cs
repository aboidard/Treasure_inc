using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The carts of the way back from the mine, hooked one behind the other: the more loot, the more carts. The server still
/// names the four sizes of its bill after boats ("rowboat", "sloop", "brig", "galleon"): they are 1, 2, 3 and 4 carts.
/// The places and sizes of the carts are those of the prefab; what hooks a cart to the one before it is its child.
/// </summary>
public class MineConvoyView : MonoBehaviour
{
    [Tooltip("In the order they are added; the first one is always there")]
    public Image[] carts;
    public Sprite full;
    public Sprite empty;
    [Tooltip("The carts that are not needed yet; transparent to hide them")]
    public Color missing = new Color(0f, 0f, 0f, 0.35f);

    /// <param name="size">the boat of the server</param>
    public static int Count(string size)
    {
        switch (size)
        {
            case "rowboat": return 1;
            case "sloop": return 2;
            case "brig": return 3;
            default: return 4;
        }
    }

    /// <summary>"3 chariots".</summary>
    public static string Name(string size) => L.N("mine.count.cart", Count(size));

    /// <param name="lastEmpty">nothing, or not much, is in the last cart yet</param>
    public void Show(int count, bool lastEmpty)
    {
        for (int i = 0; i < carts.Length; i++)
        {
            bool needed = i < count;
            carts[i].sprite = !needed || (lastEmpty && i == count - 1) ? empty : full;
            carts[i].color = needed ? Color.white : missing;
            carts[i].enabled = carts[i].sprite != null && (needed || missing.a > 0f);
            foreach (Transform hook in carts[i].transform) hook.gameObject.SetActive(needed);
        }
    }

    // ---------------------------------------------------------------- the layout built by code

    /// <summary>Four carts on a line, without their drawings (they are in the prefab).</summary>
    /// <param name="step">from a cart to the next one; negative when the convoy is hooked leftward</param>
    public static MineConvoyView Build(RectTransform root, Vector2 cart, float step, float first)
    {
        MineConvoyView view = root.gameObject.AddComponent<MineConvoyView>();
        view.carts = new Image[4];
        for (int i = 0; i < view.carts.Length; i++)
        {
            RectTransform place = UIBuilder.Child("Cart" + (i + 1), root, Vector2.zero, new Vector2(first + i * step, 0f), cart);
            place.pivot = new Vector2(0.5f, 0f);
            view.carts[i] = UIBuilder.Image(place, null, Color.white, false);
            view.carts[i].enabled = false;
            if (i == 0) continue;
            // over the gap with the cart before, at the height of the axles
            float gap = Mathf.Abs(step) - cart.x * 0.8f;
            RectTransform hook = UIBuilder.Child("Hook", place, new Vector2(step > 0f ? 0f : 1f, 0.27f), Vector2.zero, new Vector2(gap, cart.y * 0.07f));
            UIBuilder.Image(hook, null, new Color(0.09f, 0.04f, 0.04f), false);
        }
        return view;
    }
}
