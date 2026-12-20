using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// ONE-SHOT: puts the UI of the potion of experience in the open MainScene, where the code would build it, so that it
/// can be placed in the editor (WYSIWYG): the bar of the bonus ("XpBoostBar" under the HUD, with "Fill" and "Label")
/// and the button "Utiliser" ("UseButton" under the card of ItemInfoPanel). Run it once (menu Treasure Inc), adjust
/// the objects, save the scene, then delete this script and commit.
/// </summary>
public static class XpBoostSceneSetup
{
    [MenuItem("Treasure Inc/Ajouter l'UI de la potion d'XP")]
    public static void AddToScene()
    {
        // the builders take the look of the inventory panel, which is only set while playing
        bool borrowed = InventoryPanel.instance == null;
        if (borrowed) InventoryPanel.instance = Object.FindObjectOfType<InventoryPanel>(true);
        try
        {
            Add();
        }
        finally
        {
            if (borrowed) InventoryPanel.instance = null;
        }
    }

    private static void Add()
    {
        ItemInfoPanel info = Object.FindObjectOfType<ItemInfoPanel>(true);
        Canvas canvas = info != null ? info.GetComponentInParent<Canvas>(true)?.rootCanvas : null;
        if (InventoryPanel.instance == null || info == null || canvas == null)
        {
            Debug.LogError("Ouvrir MainScene : InventoryPanel, ItemInfoPanel ou le Canvas est introuvable.");
            return;
        }

        bool changed = false;
        if (FindDeep(canvas.transform, XpBoostBar.ObjectName) == null)
        {
            RectTransform bar = XpBoostBar.Build(canvas);
            Undo.RegisterCreatedObjectUndo(bar.gameObject, "XpBoostBar");
            changed = true;
        }
        else Debug.Log("XpBoostBar est déjà dans la scène.");

        if (info.useButton == null && FindDeep(info.itemInfoPanel.transform, ItemInfoPanel.UseButtonName) == null)
        {
            RectTransform button = ItemInfoPanel.BuildUseButton((RectTransform)info.properties.transform.parent);
            Undo.RegisterCreatedObjectUndo(button.gameObject, "UseButton");
            Undo.RecordObject(info, "UseButton");
            info.useButton = button.GetComponent<UnityEngine.UI.Button>();
            changed = true;
        }
        else Debug.Log("UseButton est déjà dans la scène.");

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(info.gameObject.scene);
            Debug.Log("UI de la potion d'XP ajoutée : la placer, enregistrer la scène, puis supprimer XpBoostSceneSetup.cs.");
        }
    }

    private static Transform FindDeep(Transform root, string childName)
    {
        foreach (Transform child in root)
        {
            if (child.name == childName) return child;
            Transform found = FindDeep(child, childName);
            if (found != null) return found;
        }
        return null;
    }
}
