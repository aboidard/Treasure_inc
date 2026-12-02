using UnityEngine;
using UnityEngine.UI;

public class ItemInfoPanel : MonoBehaviour
{
    public GameObject itemInfoPanel;
    public new Text name;
    public Text properties;
    public Text description;
    public Image image;
    public static ItemInfoPanel instance;

    /// <summary>
    /// The properties scroll in the rectangle the scene gives them: built by code around the text, the first time an
    /// item is shown, so that the price, the slot, the stats and the skills never cover the description.
    /// </summary>
    private ScrollRect propertiesScroll;
    private const float SCROLLBAR_WIDTH = 10f;
    private const float SCROLLBAR_SPACING = 6f;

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

    public void ShowItemInfo(Item item)
    {
        name.text = item.GetColoredName();
        // the stats of an equipment are shown with the price, above the description
        properties.text = "Prix : " + item.price;
        if (item.IsEquipable)
        {
            properties.text += "\n<b>" + Equipment.SlotName(item.Slot) + "</b>\n" + Equipment.Describe(item.stats);
        }
        properties.supportRichText = true;
        BuildPropertiesScroll();
        description.text = item.description;
        image.sprite = item.graphics;

        OpenPanel();
        ScrollPropertiesToTop();
    }

    /// <summary>
    /// Puts the properties text in a vertical ScrollRect taking the place of its rectangle: the text keeps its size
    /// and grows downwards with its lines, the viewport cuts what goes beyond, and a thin scrollbar shows there is more.
    /// </summary>
    private void BuildPropertiesScroll()
    {
        if (propertiesScroll != null || properties == null) return;

        RectTransform text = properties.rectTransform;
        RectTransform area = new GameObject("PropertiesScroll", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(text.parent, false);
        area.SetSiblingIndex(text.GetSiblingIndex());
        area.anchorMin = text.anchorMin;
        area.anchorMax = text.anchorMax;
        area.pivot = text.pivot;
        area.anchoredPosition = text.anchoredPosition;
        area.sizeDelta = text.sizeDelta;
        area.localScale = text.localScale;
        // invisible, but it catches the drags made between the lines
        UIBuilder.Image(area, null, new Color(1f, 1f, 1f, 0f), true);

        RectTransform viewport = UIBuilder.Child("Viewport", area, Vector2.zero, Vector2.one);
        viewport.pivot = new Vector2(0f, 1f);
        viewport.gameObject.AddComponent<RectMask2D>();

        // the text becomes the content: as wide as the viewport, as tall as its lines
        text.SetParent(viewport, false);
        text.anchorMin = new Vector2(0f, 1f);
        text.anchorMax = new Vector2(1f, 1f);
        text.pivot = new Vector2(0.5f, 1f);
        text.anchoredPosition = Vector2.zero;
        text.sizeDelta = Vector2.zero;
        text.localScale = Vector3.one;
        properties.resizeTextForBestFit = false;
        properties.horizontalOverflow = HorizontalWrapMode.Wrap;
        properties.verticalOverflow = VerticalWrapMode.Overflow;
        properties.raycastTarget = false;
        ContentSizeFitter fitter = text.gameObject.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = text.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform bar = UIBuilder.Child("Scrollbar", area, new Vector2(1f, 0f), new Vector2(1f, 1f));
        bar.pivot = new Vector2(1f, 1f);
        bar.sizeDelta = new Vector2(SCROLLBAR_WIDTH, 0f);
        Color ink = properties.color;
        UIBuilder.Image(bar, null, new Color(ink.r, ink.g, ink.b, 0.12f), true);
        RectTransform slidingArea = UIBuilder.Child("Sliding Area", bar, Vector2.zero, Vector2.one);
        RectTransform handle = UIBuilder.Child("Handle", slidingArea, Vector2.zero, Vector2.one);
        Image handleImage = UIBuilder.Image(handle, null, new Color(ink.r, ink.g, ink.b, 0.6f), true);
        Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        propertiesScroll = area.gameObject.AddComponent<ScrollRect>();
        propertiesScroll.content = text;
        propertiesScroll.viewport = viewport;
        propertiesScroll.horizontal = false;
        propertiesScroll.vertical = true;
        propertiesScroll.movementType = ScrollRect.MovementType.Clamped;
        propertiesScroll.inertia = true;
        propertiesScroll.scrollSensitivity = 30f;
        propertiesScroll.verticalScrollbar = scrollbar;
        // the scrollbar only shows when the lines do not all fit, and the text then makes room for it
        propertiesScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        propertiesScroll.verticalScrollbarSpacing = SCROLLBAR_SPACING;
    }

    /// <summary>Each item is shown from its first line.</summary>
    private void ScrollPropertiesToTop()
    {
        if (propertiesScroll == null) return;
        propertiesScroll.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate(propertiesScroll.content);
        propertiesScroll.content.anchoredPosition = Vector2.zero;
        propertiesScroll.verticalNormalizedPosition = 1f;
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
