using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Adds to the open scene what the map of the story is made of, under LocationGridPanel of the panel that sends the
/// expeditions: the drawing of the region (StoryMap), the scout and treasure map buttons, the strip of the chosen case
/// (CaseInfo) and the "SOON" veil. It also lays the block out: a bigger map, higher, with the strip and the price under
/// it, above the send button. Then everything can be moved and resized in the editor: the game only finds and fills
/// these objects (SendExpeditionPanel.BuildStoryLayout). What already exists is kept as it is; delete an object to
/// have it built again. Save the scene afterwards.
/// </summary>
public static class StoryMapLayout
{
    // the room kept around the map, in the units of the canvas
    private const float Buttons = 70f;
    private const float Gap = 6f;
    private const float Strip = 76f;
    private const float Price = 70f;

    [MenuItem("Treasure Inc/Mode histoire/Créer l'interface de la carte")]
    public static void Create()
    {
        SendExpeditionPanel panel = Object.FindObjectOfType<SendExpeditionPanel>(true);
        InventoryPanel model = Object.FindObjectOfType<InventoryPanel>(true);
        if (panel == null || model == null || panel.locationGridPanel == null)
        {
            EditorUtility.DisplayDialog("Mode histoire",
                "Ouvrez MainScene : il faut le panneau d'envoi d'expédition (SendExpeditionPanel) et l'inventaire.", "OK");
            return;
        }

        // the look of what is built (font, buttons) comes from the inventory panel, as in the game
        InventoryPanel before = InventoryPanel.instance;
        InventoryPanel.instance = model;
        try
        {
            Layout(panel);
            Canvas.ForceUpdateCanvases();
            panel.BuildStoryLayout();
        }
        finally
        {
            InventoryPanel.instance = before;
        }
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeObject = panel.locationGridPanel.transform.parent.gameObject;
        Debug.Log("Mode histoire : l'interface de la carte est dans la scène, sous LocationPanel/LocationGridPanel. "
            + "Enregistrez la scène.");
    }

    /// <summary>
    /// Between the name of the location and the send button: the buttons over the map, the map (bigger, with the
    /// proportions it had), the strip of the case under it, then the price.
    /// </summary>
    private static void Layout(SendExpeditionPanel panel)
    {
        RectTransform map = panel.locationGridPanel.transform.parent as RectTransform;
        RectTransform root = map != null ? map.parent as RectTransform : null;
        RectTransform price = panel.costText != null ? panel.costText.transform.parent as RectTransform : null;
        RectTransform send = panel.SendButton;
        if (map == null || root == null || panel.locationText == null || send == null) return;

        Canvas.ForceUpdateCanvases();
        float top = Bounds(root, panel.locationText.rectTransform).yMin - 10f;
        float bottom = Bounds(root, send).yMax + 10f;
        float ratio = map.rect.height > 0f ? map.rect.width / map.rect.height : 2f;
        float height = top - bottom - (Buttons + Gap + Gap + Strip + Gap + Price);
        float width = height * ratio;
        float widest = root.rect.width * 0.92f;
        if (width > widest)
        {
            width = widest;
            height = width / ratio;
        }
        if (height < 100f) return;
        // what is left over goes evenly above and below the block
        float block = Buttons + Gap + height + Gap + Strip + Gap + Price;
        float mapTop = top - (top - bottom - block) / 2f - Buttons - Gap;

        Undo.RecordObject(map, "Mode histoire : carte");
        Place(root, map, mapTop - height / 2f, width, height);
        if (price != null)
        {
            Undo.RecordObject(price, "Mode histoire : prix");
            float priceTop = mapTop - height - Gap - Strip - Gap;
            Place(root, price, priceTop - Price / 2f, price.rect.width, Price);
        }
    }

    /// <summary>A rectangle anchored on the center of its parent, at a height of the parent (from its center).</summary>
    private static void Place(RectTransform root, RectTransform rect, float centerY, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, centerY - root.rect.center.y);
    }

    /// <summary>The rectangle of a child, in the coordinates of a parent.</summary>
    private static Rect Bounds(RectTransform root, RectTransform child)
    {
        Vector3[] corners = new Vector3[4];
        child.GetWorldCorners(corners);
        Vector2 min = root.InverseTransformPoint(corners[0]);
        Vector2 max = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
