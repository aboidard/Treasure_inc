using UnityEngine;
using UnityEngine.UI;

public class ItemInfoPanel : MonoBehaviour
{
    public GameObject itemInfoPanel;
    public new Text name;
    public Text properties;
    public Text description;
    public Image image;
    /// <summary>
    /// "Utiliser", under the card, for an item of the inventory that can be used (a potion of experience). Laid out
    /// in the scene ("UseButton" under the card); built there by code when the scene has none.
    /// </summary>
    public Button useButton;
    public static ItemInfoPanel instance;

    public const string UseButtonName = "UseButton";

    /// <summary>The item shown, and whether it was opened from the inventory (only there can it be used).</summary>
    private Item shown;
    private bool fromInventory;
    private bool useBound;

    /// <summary>What scrolls under the name: the properties beside the picture, then the description.</summary>
    private ScrollRect scroll;
    private RectTransform content;

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    private void Start()
    {
        ClosePanel();
    }

    /// <param name="inInventory">true when opened from the inventory: an item that can be used shows "Utiliser"</param>
    public void ShowItemInfo(Item item, bool inInventory = false)
    {
        shown = item;
        fromInventory = inInventory;
        BindUseButton();
        BuildScroll();
        name.text = item.GetColoredName();
        // the stats of an equipment are shown with the price, above the description
        // a raw material has no price: how much of it there is
        properties.text = item.IsMaterial ? L.F("item.quantity", UIBuilder.Number(item.quantity)) : L.F("item.price", Coins.Amount(item.price));
        if (item.IsEquipable)
        {
            properties.text += "\n<b>" + Equipment.SlotName(item.Slot) + "</b>\n" + Equipment.Describe(item.stats);
        }
        CoinIcons.Show(properties);
        description.text = item.DisplayDescription;
        description.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(item.description));
        image.sprite = item.graphics;
        if (useButton != null) useButton.gameObject.SetActive(fromInventory && ItemUseManager.CanUse(item));

        OpenPanel();
        // each item is read from its top
        scroll.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        scroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>
    /// Puts the properties, the picture and the description of the scene into a list that scrolls, from under the
    /// name to the bottom of the description panel: the texts keep their size, however many lines an item has.
    /// The card is moved above the close button, which covered it, so that it can be dragged; touching it without
    /// dragging still closes the panel.
    /// </summary>
    private void BuildScroll()
    {
        if (scroll != null) return;
        RectTransform card = (RectTransform)properties.transform.parent;
        RectTransform descriptionPanel = (RectTransform)description.transform.parent;
        Rect top = RectIn(name.rectTransform);
        Rect bottom = RectIn(descriptionPanel);

        RectTransform viewport = NewChild("Scroll", card);
        viewport.anchorMin = viewport.anchorMax = viewport.pivot = new Vector2(0.5f, 0.5f);
        viewport.sizeDelta = new Vector2(bottom.width, top.yMin - bottom.yMin);
        viewport.anchoredPosition = new Vector2(bottom.center.x, (top.yMin + bottom.yMin) / 2f);
        // invisible, but it catches the drags anywhere in the list
        viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = NewChild("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup list = content.gameObject.AddComponent<VerticalLayoutGroup>();
        list.spacing = 20f;
        list.padding = new RectOffset(0, 0, 0, 20);
        Controls(list);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // the properties on the left, the picture on the right, as before
        RectTransform header = NewChild("Header", content);
        HorizontalLayoutGroup row = header.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 20f;
        Controls(row);
        Vector2 pictureSize = image.rectTransform.rect.size;
        properties.resizeTextForBestFit = false;
        properties.supportRichText = true;
        properties.horizontalOverflow = HorizontalWrapMode.Wrap;
        properties.transform.SetParent(header, false);
        properties.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        image.transform.SetParent(header, false);
        image.preserveAspect = true;
        LayoutElement picture = image.gameObject.AddComponent<LayoutElement>();
        picture.minWidth = picture.preferredWidth = pictureSize.x;
        picture.minHeight = picture.preferredHeight = pictureSize.y;

        // the description, in its frame, as tall as its text
        descriptionPanel.SetParent(content, false);
        VerticalLayoutGroup frame = descriptionPanel.gameObject.AddComponent<VerticalLayoutGroup>();
        frame.padding = new RectOffset(20, 20, 15, 15);
        Controls(frame);
        description.resizeTextForBestFit = false;
        description.horizontalOverflow = HorizontalWrapMode.Wrap;
        description.alignment = TextAnchor.UpperLeft;

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        card.SetAsLastSibling();
        Button close = card.gameObject.AddComponent<Button>();
        close.transition = Selectable.Transition.None;
        close.onClick.AddListener(ClosePanel);
    }

    /// <summary>The button of the scene, found by its name, or built under the card when the scene has none.</summary>
    private void BindUseButton()
    {
        if (useBound) return;
        useBound = true;
        if (useButton == null)
        {
            Transform found = FindDeep(itemInfoPanel.transform, UseButtonName);
            useButton = found != null ? found.GetComponent<Button>() : null;
        }
        if (useButton == null)
        {
            // the card, before BuildScroll moves the properties into its list
            RectTransform card = scroll != null ? (RectTransform)scroll.transform.parent
                : (RectTransform)properties.transform.parent;
            useButton = BuildUseButton(card).GetComponent<Button>();
        }
        useButton.onClick.AddListener(UseShownItem);
        Text label = useButton.GetComponentInChildren<Text>(true);
        if (label != null) label.text = L.T("item.use");
    }

    /// <summary>
    /// The button "Utiliser" centered under the card. Also used by the editor to put it in the scene once
    /// (Treasure Inc > Ajouter l'UI de la potion d'XP).
    /// </summary>
    public static RectTransform BuildUseButton(RectTransform card)
    {
        RectTransform rect = UIBuilder.Child(UseButtonName, card, new Vector2(0.5f, 0f), new Vector2(0f, -80f),
            new Vector2(380f, 110f));
        UIBuilder.Button(rect, L.T("item.use"), 48, () => { });
        rect.gameObject.SetActive(false);
        return rect;
    }

    /// <summary>Uses the item shown: a potion gives its bonus, then leaves the inventory.</summary>
    private void UseShownItem()
    {
        Item item = shown;
        if (item == null || !ItemUseManager.CanUse(item) || ItemUseManager.Instance.isBusy) return;
        ItemUseManager.Instance.Use(item, ok =>
        {
            if (!ok) return;
            ClosePanel();
            // the potion is no longer in the list
            if (InventoryPanel.instance != null && InventoryPanel.instance.IsShown) InventoryPanel.instance.Show();
            MessagePanel.instance.DisplayMessage(L.T("xp_boost.used.title"),
                L.F("xp_boost.used.body", XpBoost.FactorText, Quest.Duration(XpBoost.SecondsLeft)), Sfx.RareItem);
        });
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

    /// <summary>The rectangle of a child of the card, in the coordinates of the card.</summary>
    private static Rect RectIn(RectTransform child)
    {
        Rect rect = child.rect;
        rect.position += (Vector2)child.localPosition;
        return rect;
    }

    private static RectTransform NewChild(string childName, Transform parent)
    {
        RectTransform child = new GameObject(childName, typeof(RectTransform)).GetComponent<RectTransform>();
        child.SetParent(parent, false);
        return child;
    }

    /// <summary>A layout that sizes its children to what they need, without stretching them.</summary>
    private static void Controls(HorizontalOrVerticalLayoutGroup layout)
    {
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = layout is VerticalLayoutGroup;
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.UpperLeft;
    }

    public void OpenPanel()
    {
        itemInfoPanel.transform.position = new Vector3(Screen.width / 2, Screen.height / 2, 0);
        itemInfoPanel.SetActive(true);
    }

    public void ClosePanel()
    {
        itemInfoPanel.SetActive(false);
    }
}
