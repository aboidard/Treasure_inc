using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A line of the forge (ForgePanel): what is made, what it takes and the buttons. The two models, one for the items and
/// one for the ingots and the cloth, are in the prefab of the panel; the code copies and fills them.
/// </summary>
public class ForgeRow : MonoBehaviour
{
    [Serializable]
    public class Ingredient
    {
        public GameObject root;
        public Image icon;
        public Text count;
    }

    public Image frame;
    public Image icon;
    public Text title;
    public Text detail;
    /// <summary>The gold for an item, what the user already has for a material.</summary>
    public Text cost;
    public Ingredient[] ingredients;
    public Button makeButton;
    /// <summary>Makes as many as possible; none on the line of an item.</summary>
    public Button makeAllButton;
    [Header("What the user has enough of, and what is missing")]
    public Color enoughColor = new Color(1f, 0.88f, 0.45f);
    public Color missingColor = new Color(1f, 0.45f, 0.4f);

    public void Show(Sprite sprite, string name, string subtitle, Rarity rarity)
    {
        icon.sprite = sprite;
        title.text = name;
        detail.text = subtitle;
        Color color = Item.getRarityColor(rarity);
        frame.color = new Color(color.r, color.g, color.b, frame.color.a);
    }

    public void ShowCost(string text, bool enough)
    {
        Coins.Write(cost, text);
        cost.color = enough ? enoughColor : missingColor;
    }

    /// <summary>The materials it takes: how many the user has, out of how many are needed.</summary>
    public void ShowIngredients(IEnumerable<KeyValuePair<string, int>> needed)
    {
        int shown = 0;
        foreach (KeyValuePair<string, int> material in needed)
        {
            if (shown == ingredients.Length) break;
            Ingredient slot = ingredients[shown++];
            int owned = Inventory.Instance.Materials.Of(material.Key);
            slot.root.SetActive(true);
            slot.icon.sprite = RawMaterial.SpriteOf(material.Key);
            slot.count.text = UIBuilder.Number(owned) + " / " + UIBuilder.Number(material.Value);
            slot.count.color = owned >= material.Value ? enoughColor : missingColor;
        }
        for (; shown < ingredients.Length; shown++) ingredients[shown].root.SetActive(false);
    }

    public static void SetButton(Button button, string label, bool interactable, UnityEngine.Events.UnityAction onClick)
    {
        button.GetComponentInChildren<Text>(true).text = label;
        button.interactable = interactable;
        button.onClick.AddListener(onClick);
    }
}
