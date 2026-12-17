using UnityEngine;
using UnityEngine.UI;

public class ObjectPanel : MonoBehaviour
{
    public Text itemName;
    public Image itemImage;
    public Image itemBorder;
    public Item item;
    public Toggle deleteToggle;
    private GameObject gearIcon;
    private static Sprite gearSprite;

    /// <summary>Shows an item: its name, its picture, the color of its rarity and a gear when it can be equipped.</summary>
    public void SetItem(Item item)
    {
        this.item = item;
        itemName.text = item.DisplayName;
        itemImage.sprite = item.graphics;
        itemBorder.color = Item.getRarityColor(item.rarity);
        ShowGear(item.IsEquipable);
    }

    private void ShowGear(bool equipable)
    {
        if (gearIcon == null)
        {
            if (!equipable) return;
            if (gearSprite == null) gearSprite = Resources.Load<Sprite>("Sprites/gear");
            // small, in the bottom right corner of the picture; it lets the clicks reach the buttons
            RectTransform rect = UIBuilder.Child("Gear", itemImage.transform, new Vector2(0.72f, 0.02f), new Vector2(0.98f, 0.28f));
            UIBuilder.Image(rect, gearSprite, Color.white, false).preserveAspect = true;
            gearIcon = rect.gameObject;
        }
        gearIcon.SetActive(equipable);
    }

    /// <summary>The name of the small icon, top right of the picture, of an item a bonus brought (see ShowBonus).</summary>
    public const string BonusIconName = "BonusIcon";
    private Image bonusIcon;

    /// <summary>
    /// The small icon of the bonus that brought the item, in the top right corner of its picture: the pickaxe of the
    /// scout, the treasure map, the portrait of the character; none when sprite is null. The icon is the object
    /// BonusIcon of the prefab (Treasure Inc > Objets > Ajouter l'icône de bonus), built here if it is missing.
    /// </summary>
    public void ShowBonus(Sprite sprite)
    {
        if (bonusIcon == null)
        {
            Transform found = FindDeep(transform, BonusIconName);
            if (found != null) bonusIcon = found.GetComponent<Image>();
            if (bonusIcon == null)
            {
                if (sprite == null) return;
                Transform frame = itemBorder != null ? itemBorder.transform : itemImage.transform;
                RectTransform rect = UIBuilder.Child(BonusIconName, frame, new Vector2(0.64f, 0.64f), new Vector2(1.08f, 1.08f));
                bonusIcon = UIBuilder.Image(rect, null, Color.white, false);
                bonusIcon.preserveAspect = true;
            }
        }
        bonusIcon.raycastTarget = false;
        bonusIcon.sprite = sprite;
        bonusIcon.gameObject.SetActive(sprite != null);
        if (sprite != null) bonusIcon.transform.SetAsLastSibling();
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    public void GetItem()
    {
        // Inventory inventory = Inventory.Instance;
        // if(inventory.coinsCount >= item.price)
        // {
        //     inventory.content.Add(item);
        //     inventory.UpdateInventoryUI();
        //     inventory.coinsCount -= item.price;
        //     inventory.UpdateTextUI();
        // }
    }
    public void SellItem()
    {
        // Inventory inventory = Inventory.Instance;
        // if(inventory.coinsCount >= item.price)
        // {
        //     inventory.content.Add(item);
        //     inventory.UpdateInventoryUI();
        //     inventory.coinsCount -= item.price;
        //     inventory.UpdateTextUI();
        // }
    }

    public void GetUiItem()
    {

    }

    public void OnClickInfoButton()
    {
        // while a slot is being filled, a click on an item shows what it changes, and a second one equips it
        if (InventoryPanel.instance != null && InventoryPanel.instance.IsEquipMode && InventoryPanel.instance.OwnsPanel(this))
        {
            InventoryPanel.instance.SelectForEquip(this);
            return;
        }
        ItemInfoPanel.instance.ShowItemInfo(item);
    }
}
