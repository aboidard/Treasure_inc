using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adds to the open scene what the map of the story is made of, under LocationGridPanel of the panel that sends the
/// expeditions: the drawing of the region (StoryMap), the scout and treasure map buttons, the strip of the chosen case
/// (CaseInfo) and the "SOON" veil. It also lays the block out: a bigger map, higher, with the strip under it, above the
/// send button, and puts the price in the send button. Then everything can be moved and resized in the editor: the game only finds and fills
/// these objects (SendExpeditionPanel.BuildStoryLayout). What already exists is kept as it is; delete an object to
/// have it built again. Save the scene afterwards.
/// </summary>
public static class StoryMapLayout
{
    // the room kept around the map, in the units of the canvas
    private const float Buttons = 70f;
    private const float Gap = 6f;
    private const float Strip = 76f;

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
            MovePrice(panel);
            Canvas.ForceUpdateCanvases();
            panel.BuildStoryLayout();
            UpdateStrip(panel);
            Canvas.ForceUpdateCanvases();
            Responsive(panel);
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
    /// Makes the map follow the size of the screen: the map, its buttons, the strip of its case and the price are
    /// anchored on the share of their parent they cover now (nothing moves on the screen of the editor), and the grid
    /// keeps its proportions inside the map, whatever the screen (AspectRatioFitter). Then, moving or resizing them in
    /// the editor keeps them responsive.
    /// </summary>
    [MenuItem("Treasure Inc/Mode histoire/Rendre la carte responsive")]
    public static void MakeResponsive()
    {
        SendExpeditionPanel panel = Object.FindObjectOfType<SendExpeditionPanel>(true);
        if (panel == null || panel.locationGridPanel == null)
        {
            EditorUtility.DisplayDialog("Mode histoire", "Ouvrez MainScene : il faut le panneau d'envoi d'expédition.", "OK");
            return;
        }
        Canvas.ForceUpdateCanvases();
        Responsive(panel);
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeObject = panel.locationGridPanel.transform.parent.gameObject;
        Debug.Log("Mode histoire : la carte suit la taille de l'écran. Enregistrez la scène.");
    }

    private static void Responsive(SendExpeditionPanel panel)
    {
        RectTransform grid = (RectTransform)panel.locationGridPanel.transform;
        RectTransform map = grid.parent as RectTransform;
        // what is laid out against the grid first, while the grid still has its size of now
        foreach (string name in new[] { "ScoutButton", "TreasureMapButton", "CaseInfo" })
        {
            RectTransform part = grid.Find(name) as RectTransform;
            if (part != null) ToAnchors(part);
        }
        if (map != null) ToAnchors(map);
        RectTransform price = panel.costText != null ? panel.costText.transform.parent as RectTransform : null;
        if (price != null && price != panel.SendButton) ToAnchors(price);

        // the layout of the grid of before is done by the game (SendExpeditionPanel.LayoutCases): it must not fight
        // the proportions
        foreach (Behaviour layout in grid.GetComponents<LayoutGroup>())
        {
            Undo.RecordObject(layout, "Mode histoire : carte responsive");
            layout.enabled = false;
        }
        ContentSizeFitter fitter = grid.GetComponent<ContentSizeFitter>();
        if (fitter != null)
        {
            Undo.RecordObject(fitter, "Mode histoire : carte responsive");
            fitter.enabled = false;
        }
        AspectRatioFitter ratio = grid.GetComponent<AspectRatioFitter>();
        if (ratio == null) ratio = Undo.AddComponent<AspectRatioFitter>(grid.gameObject);
        else Undo.RecordObject(ratio, "Mode histoire : carte responsive");
        ratio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (grid.rect.height > 0f) ratio.aspectRatio = grid.rect.width / grid.rect.height;
    }

    /// <summary>A rectangle anchored on the share of its parent it covers now, without offsets: it does not move.</summary>
    private static void ToAnchors(RectTransform rect)
    {
        RectTransform parent = rect.parent as RectTransform;
        if (parent == null || parent.rect.width <= 0f || parent.rect.height <= 0f) return;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector2 min = parent.InverseTransformPoint(corners[0]);
        Vector2 max = parent.InverseTransformPoint(corners[2]);
        Rect area = parent.rect;
        Undo.RecordObject(rect, "Mode histoire : carte responsive");
        rect.anchorMin = new Vector2((min.x - area.xMin) / area.width, (min.y - area.yMin) / area.height);
        rect.anchorMax = new Vector2((max.x - area.xMin) / area.width, (max.y - area.yMin) / area.height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Brings the strip of the case (CaseInfo) of the scene up to date: the bar of the dig progress takes the width the
    /// percent had, and the percent and the mark of the floor of before are removed. Nothing else is changed.
    /// </summary>
    [MenuItem("Treasure Inc/Mode histoire/Mettre à jour le bandeau de la case")]
    public static void UpdateCaseStrip()
    {
        SendExpeditionPanel panel = Object.FindObjectOfType<SendExpeditionPanel>(true);
        if (panel == null || !UpdateStrip(panel))
        {
            EditorUtility.DisplayDialog("Mode histoire",
                "Ouvrez MainScene : il faut le bandeau de la case (LocationGridPanel/CaseInfo). "
                + "Lancez d'abord « Créer l'interface de la carte ».", "OK");
            return;
        }
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeObject = panel.locationGridPanel.transform.Find("CaseInfo").gameObject;
        Debug.Log("Mode histoire : le bandeau de la case est à jour. Enregistrez la scène.");
    }

    private static bool UpdateStrip(SendExpeditionPanel panel)
    {
        Transform strip = panel.locationGridPanel != null ? panel.locationGridPanel.transform.Find("CaseInfo") : null;
        if (strip == null) return false;
        Transform percent = strip.Find("Percent");
        RectTransform bar = strip.Find("Bar") as RectTransform;
        if (bar != null && percent != null)
        {
            // the bar goes on up to where the percent ended
            RectTransform end = (RectTransform)percent;
            Undo.RecordObject(bar, "Mode histoire : bandeau de la case");
            bar.anchorMax = new Vector2(end.anchorMax.x, bar.anchorMax.y);
            bar.offsetMax = new Vector2(end.offsetMax.x, bar.offsetMax.y);
        }
        if (percent != null) Undo.DestroyObjectImmediate(percent.gameObject);
        Transform floor = bar != null ? bar.Find("Floor") : null;
        if (floor != null) Undo.DestroyObjectImmediate(floor.gameObject);

        // what the editor shows, as in the game for a case dug twice (the game writes over it)
        Sample(strip, "Label", "Avancée des fouilles");
        Sample(strip, "Details", "Passages : 2   Ça sent le trésor… ou le rat crevé. Seul un éclaireur peut trancher.");
        Sample(strip, "Prompt", "Choisissez une case");
        Transform prompt = strip.Find("Prompt");
        if (prompt != null)
        {
            Undo.RecordObject(prompt.gameObject, "Mode histoire : bandeau de la case");
            prompt.gameObject.SetActive(false);
        }
        RectTransform fill = bar != null ? bar.Find("Fill") as RectTransform : null;
        if (fill != null)
        {
            Undo.RecordObject(fill, "Mode histoire : bandeau de la case");
            fill.anchorMax = new Vector2(0.5f, fill.anchorMax.y);
            Image image = fill.GetComponent<Image>();
            if (image != null)
            {
                Undo.RecordObject(image, "Mode histoire : bandeau de la case");
                image.color = new Color(0.8f, 0.5f, 0.15f);
            }
        }
        return true;
    }

    private static void Sample(Transform strip, string name, string content)
    {
        Transform part = strip.Find(name);
        Text text = part != null ? part.GetComponent<Text>() : null;
        if (text == null) return;
        Undo.RecordObject(text, "Mode histoire : bandeau de la case");
        text.text = content;
    }

    /// <summary>
    /// Puts the price (MoneyCost: its text and its coin) in the send button, on the right of its label; the game goes on
    /// filling it where it is. Nothing else is changed.
    /// </summary>
    [MenuItem("Treasure Inc/Mode histoire/Mettre le prix dans le bouton Envoyer")]
    public static void MovePriceIntoSendButton()
    {
        SendExpeditionPanel panel = Object.FindObjectOfType<SendExpeditionPanel>(true);
        if (panel == null || !MovePrice(panel))
        {
            EditorUtility.DisplayDialog("Mode histoire",
                "Ouvrez MainScene : il faut le panneau d'envoi d'expédition, son prix (MoneyCost) et son bouton Envoyer.", "OK");
            return;
        }
        EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
        Selection.activeObject = panel.SendButton.gameObject;
        Debug.Log("Mode histoire : le prix est dans le bouton Envoyer (SendButton/MoneyCost). Enregistrez la scène.");
    }

    /// <summary>The label of the send button on its left, the price on its right; false if one of them is missing.</summary>
    private static bool MovePrice(SendExpeditionPanel panel)
    {
        RectTransform price = panel.costText != null ? panel.costText.transform.parent as RectTransform : null;
        RectTransform send = panel.SendButton;
        if (price == null || send == null) return false;
        if (price.parent == send) return true;

        Text label = send.GetComponentInChildren<Text>(true);
        if (label != null)
        {
            Undo.RecordObject(label.rectTransform, "Mode histoire : bouton Envoyer");
            Stretch(label.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.56f, 0.92f));
            label.alignment = TextAnchor.MiddleCenter;
        }
        Undo.SetTransformParent(price, send, "Mode histoire : prix dans le bouton Envoyer");
        Undo.RecordObject(price, "Mode histoire : prix dans le bouton Envoyer");
        Stretch(price, new Vector2(0.56f, 0.14f), new Vector2(0.96f, 0.86f));
        // the price does not take the touches of the button
        foreach (Graphic graphic in price.GetComponentsInChildren<Graphic>(true))
        {
            Undo.RecordObject(graphic, "Mode histoire : prix dans le bouton Envoyer");
            graphic.raycastTarget = false;
        }
        return true;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    /// <summary>
    /// Between the name of the location and the send button: the buttons over the map, the map (bigger, with the
    /// proportions it had), then the strip of the case under it.
    /// </summary>
    private static void Layout(SendExpeditionPanel panel)
    {
        RectTransform map = panel.locationGridPanel.transform.parent as RectTransform;
        RectTransform root = map != null ? map.parent as RectTransform : null;
        RectTransform send = panel.SendButton;
        if (map == null || root == null || panel.locationText == null || send == null) return;

        Canvas.ForceUpdateCanvases();
        float top = Bounds(root, panel.locationText.rectTransform).yMin - 10f;
        float bottom = Bounds(root, send).yMax + 10f;
        float ratio = map.rect.height > 0f ? map.rect.width / map.rect.height : 2f;
        float height = top - bottom - (Buttons + Gap + Gap + Strip);
        float width = height * ratio;
        float widest = root.rect.width * 0.92f;
        if (width > widest)
        {
            width = widest;
            height = width / ratio;
        }
        if (height < 100f) return;
        // what is left over goes evenly above and below the block
        float block = Buttons + Gap + height + Gap + Strip;
        float mapTop = top - (top - bottom - block) / 2f - Buttons - Gap;

        Undo.RecordObject(map, "Mode histoire : carte");
        Place(root, map, mapTop - height / 2f, width, height);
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
