using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds to the prefab of an item (Prefabs/UI/ObjectPanel) the small icon of the bonus that brought it (BonusIcon), in
/// the top right corner of the frame of its picture, above it, hidden: the chest of an expedition shows it with the pickaxe of
/// the scout, the treasure map or the portrait of the character (ObjectPanel.ShowBonus). It can then be moved and
/// resized in the prefab; delete it to have it built again.
/// </summary>
public static class ObjectPanelLayout
{
    private const string PrefabPath = "Assets/Prefabs/UI/ObjectPanel.prefab";
    /// <summary>Where the icon lies in the frame of the picture: its top right corner, a little out of it.</summary>
    public static readonly Vector2 Min = new Vector2(0.64f, 0.64f);
    public static readonly Vector2 Max = new Vector2(1.08f, 1.08f);

    [MenuItem("Treasure Inc/Objets/Ajouter l'icône de bonus")]
    public static void AddBonusIcon()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            ObjectPanel panel = root.GetComponent<ObjectPanel>();
            if (panel == null || panel.itemImage == null)
            {
                EditorUtility.DisplayDialog("Objets", "Le prefab ObjectPanel n'a pas d'image d'objet (itemImage).", "OK");
                return;
            }
            // in the frame of the picture, drawn after it: above the frame and the picture
            RectTransform frame = panel.itemBorder != null ? panel.itemBorder.rectTransform : panel.itemImage.rectTransform;
            if (frame.Find(ObjectPanel.BonusIconName) != null)
            {
                EditorUtility.DisplayDialog("Objets", "BonusIcon existe déjà : supprimez-le pour le recréer.", "OK");
                return;
            }

            GameObject icon = new GameObject(ObjectPanel.BonusIconName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = icon.GetComponent<RectTransform>();
            rect.SetParent(frame, false);
            rect.anchorMin = Min;
            rect.anchorMax = Max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();
            Image image = icon.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            icon.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("BonusIcon ajouté à " + PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
