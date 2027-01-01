using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Garanti", on a character that came from the guarantee of the portal. Its look and its place on the card of the
/// character are in the prefab Resources/Prefabs/GuaranteedBadge; in the cells of the result, it takes the place below.
/// </summary>
public class GuaranteedBadge : MonoBehaviour
{
    private const string Prefab = "Prefabs/GuaranteedBadge";

    public Text label;
    [Tooltip("Its place in a cell of the result, from 0 to 1")]
    public Vector2 cellMin = new Vector2(0.04f, 0.25f);
    public Vector2 cellMax = new Vector2(0.96f, 0.37f);

    /// <summary>The badge of the card, hidden; null when the prefab is missing.</summary>
    public static GuaranteedBadge Create(Transform parent)
    {
        GuaranteedBadge model = Resources.Load<GuaranteedBadge>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no badge");
            return null;
        }
        GuaranteedBadge badge = Instantiate(model, parent, false);
        badge.name = model.name;
        badge.label.text = L.T("summon.guaranteed");
        badge.gameObject.SetActive(false);
        return badge;
    }

    /// <summary>The badge of a cell of the result.</summary>
    public static void CreateInCell(RectTransform cell)
    {
        GuaranteedBadge badge = Create(cell);
        if (badge == null) return;
        RectTransform rect = (RectTransform)badge.transform;
        rect.anchorMin = badge.cellMin;
        rect.anchorMax = badge.cellMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        badge.gameObject.SetActive(true);
    }
}
