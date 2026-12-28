using UnityEngine;
using UnityEngine.UI;

public class ObjectPanel : MonoBehaviour
{
    public Text itemName;
    public Image itemImage;
    public Image itemBorder;
    public Item item;
    public Toggle deleteToggle;
    /// <summary>The character who wears the item, in the inventory; null for an item nobody wears (see ShowWearer).</summary>
    public GameCharacter Wearer { get; private set; }
    private GameObject gearIcon;
    private static Sprite gearSprite;

    /// <summary>Shows an item: its name, its picture, the color of its rarity and a gear when it can be equipped.</summary>
    public void SetItem(Item item)
    {
        this.item = item;
        itemName.text = item.DisplayName;
        itemName.color = UISkins.Current.rarityText.Of(item.rarity);
        itemImage.sprite = item.graphics;
        itemBorder.color = Item.getRarityFrameColor(item.rarity);
        ShowGear(item.IsEquipable);
        ShowQuantity(item.quantity);
    }

    /// <summary>The name of the text, bottom right of the picture, telling how much there is of a raw material.</summary>
    public const string QuantityName = "Quantity";
    private Text quantityText;

    /// <summary>The object Quantity of the prefab ObjectPanel, built here if it is missing; hidden for an item.</summary>
    private void ShowQuantity(int quantity)
    {
        if (quantityText == null)
        {
            Transform found = FindDeep(transform, QuantityName);
            if (found != null) quantityText = found.GetComponent<Text>();
            if (quantityText == null)
            {
                if (quantity <= 0) return;
                quantityText = BuildQuantity(itemBorder.transform, itemName);
            }
        }
        quantityText.gameObject.SetActive(quantity > 0);
        quantityText.text = "x " + UIBuilder.Number(quantity);
    }

    public static Text BuildQuantity(Transform frame, Text model)
    {
        RectTransform rect = UIBuilder.Child(QuantityName, frame, new Vector2(0.3f, 0.04f), new Vector2(0.93f, 0.26f));
        Text text = UIBuilder.Text(rect, model, "", 48, TextAnchor.LowerRight);
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3f, -3f);
        return text;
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
    /// BonusIcon of the prefab ObjectPanel (in the frame of the picture), built here if it is missing.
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

    /// <summary>The name of the head, bottom left of the picture, of the character who wears the item (see ShowWearer).</summary>
    public const string WearerIconName = "WearerIcon";
    private Image wearerIcon;

    /// <summary>
    /// The item is worn by this character: its head is shown in the bottom left corner of the picture, where it hides
    /// neither the name nor the stats; none when wearer is null. The head is the object WearerIcon of the prefab
    /// ObjectPanel (in the frame of the picture), built here if it is missing.
    /// </summary>
    public void ShowWearer(GameCharacter wearer)
    {
        Wearer = wearer;
        Sprite head = wearer != null ? CharacterArt.Bust(wearer.graphics) : null;
        if (wearerIcon == null)
        {
            Transform found = FindDeep(transform, WearerIconName);
            if (found != null) wearerIcon = found.GetComponent<Image>();
            if (wearerIcon == null)
            {
                if (head == null) return;
                Transform frame = itemBorder != null ? itemBorder.transform : itemImage.transform;
                RectTransform rect = UIBuilder.Child(WearerIconName, frame, new Vector2(0.04f, 0.04f), new Vector2(0.38f, 0.38f));
                wearerIcon = UIBuilder.Image(rect, null, Color.white, false);
                wearerIcon.preserveAspect = true;
            }
        }
        wearerIcon.raycastTarget = false;
        wearerIcon.sprite = head;
        wearerIcon.gameObject.SetActive(head != null);
        if (head != null) wearerIcon.transform.SetAsLastSibling();
    }

    /// <summary>The name of the arrow, top left of the picture, that compares an item to the one worn (see ShowComparison).</summary>
    public const string CompareArrowName = "CompareArrow";
    private Image compareArrow;
    private static Sprite[] compareSprites;
    private static readonly Color compareUpColor = new Color(0.35f, 0.9f, 0.4f);
    private static readonly Color compareDownColor = new Color(1f, 0.35f, 0.35f);
    private static readonly Color compareEqualColor = new Color(0.7f, 0.7f, 0.7f);

    /// <summary>
    /// The arrow of the object CompareArrow of the prefab ObjectPanel: green and up when the item is better than the
    /// one worn (see Equipment.Verdict), red and down when it is worse, grey and flat when it is worth the same;
    /// hidden when verdict is null (the plain inventory).
    /// </summary>
    public void ShowComparison(int? verdict)
    {
        if (compareArrow == null)
        {
            Transform found = FindDeep(transform, CompareArrowName);
            if (found != null) compareArrow = found.GetComponent<Image>();
            if (compareArrow == null) return;
            compareArrow.raycastTarget = false;
        }
        compareArrow.gameObject.SetActive(verdict.HasValue);
        if (!verdict.HasValue) return;
        if (compareSprites == null)
        {
            compareSprites = new[]
            {
                Resources.Load<Sprite>("Sprites/compare_down"),
                Resources.Load<Sprite>("Sprites/compare_equal"),
                Resources.Load<Sprite>("Sprites/compare_up"),
            };
        }
        int index = verdict.Value + 1;
        compareArrow.sprite = compareSprites[index];
        compareArrow.color = index == 2 ? compareUpColor : index == 0 ? compareDownColor : compareEqualColor;
        compareArrow.transform.SetAsLastSibling();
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
        ItemInfoPanel.instance.ShowItemInfo(item, true);
    }
}
