using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The return screen of the mine (object "Recap" of the prefab Match3Panel): what came back, what stayed on the quay
/// for lack of gold, the bill of the boat line by line, and the gold left. While the server is asked, or when it cannot
/// be reached, only the counters and a message are shown, with a button to try again.
/// Places, sizes and colors are those of the prefab; the code fills it, and only creates the items and the lines of the
/// bill (copies of BillRow).
/// </summary>
public class MineReturnView : MonoBehaviour
{
    public Text title;
    [Tooltip("Gets a copy of the counters of the game")]
    public RectTransform counters;
    [Header("Shown while the server is asked, or cannot be reached")]
    public Text status;
    [Header("Shown with the answer of the server")]
    public GameObject content;
    public Text itemsTitle;
    public ScrollRect itemsScroll;
    [Tooltip("Shown in place of the items when nothing comes back")]
    public Text nothing;
    public Text left;
    public Text billTitle;
    public RectTransform bill;
    [Tooltip("The model of a line of the bill: its first text is the label, the second one the amount")]
    public RectTransform billRow;
    public RectTransform totalRow;
    public Text money;
    [Header("Buttons")]
    public Button closeButton;
    public Button retryButton;

    private readonly List<GameObject> created = new List<GameObject>();

    /// <summary>What Marius shows when he explains the price of the way back.</summary>
    public RectTransform BillFrame => bill;

    public void Wire(Action onClose, Action onRetry)
    {
        closeButton.onClick.AddListener(() => onClose());
        retryButton.onClick.AddListener(() => onRetry());
        closeButton.GetComponentInChildren<Text>(true).text = L.T("match3.close");
        retryButton.GetComponentInChildren<Text>(true).text = L.T("mine.retry");
        billRow.gameObject.SetActive(false);
    }

    /// <summary>The server is being asked: nothing can be closed yet.</summary>
    public void ShowWaiting(string titleText)
    {
        title.text = titleText;
        ShowMessage(L.T("mine.return.waiting"), false, false);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    /// <summary>The server did not answer (canRetry), or does not know the game any more.</summary>
    public void ShowFailure(bool canRetry)
    {
        ShowMessage(L.T(canRetry ? "mine.error.finish" : "mine.error.lost"), canRetry, true);
    }

    private void ShowMessage(string text, bool canRetry, bool canClose)
    {
        content.SetActive(false);
        status.gameObject.SetActive(true);
        status.text = text;
        retryButton.gameObject.SetActive(canRetry);
        closeButton.gameObject.SetActive(canClose);
    }

    public void ShowResult(MineResultAPI result, GameObject itemPrefab)
    {
        foreach (GameObject old in created) Destroy(old);
        created.Clear();
        status.gameObject.SetActive(false);
        content.SetActive(true);
        retryButton.gameObject.SetActive(false);
        closeButton.gameObject.SetActive(true);

        List<Item> items = result.items.Select(Item.CreateItemAPI).OrderByDescending(item => item.rarity).ToList();
        items.AddRange(RawMaterial.AsItems(result.ore, result.plant));
        itemsTitle.text = L.T("mine.return.found");
        foreach (Item item in items)
        {
            GameObject view = Instantiate(itemPrefab, itemsScroll.content);
            view.GetComponent<ObjectPanel>().SetItem(item);
            created.Add(view);
        }

        MineLeftAPI behind = result.left;
        bool anyLeft = behind != null && (behind.items.Count > 0 || behind.ore > 0 || behind.plant > 0);
        nothing.gameObject.SetActive(items.Count == 0);
        nothing.text = L.T(anyLeft ? "mine.return.nothing_paid" : "mine.return.nothing");
        left.gameObject.SetActive(anyLeft);
        if (anyLeft) left.text = L.F("mine.return.left", LeftList(behind), L.Money(result.fullPrice));

        FillBill(result.bill);
        money.text = L.F("mine.return.money", L.Money(result.money));
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)content.transform);
        Canvas.ForceUpdateCanvases();
        itemsScroll.StopMovement();
        itemsScroll.verticalNormalizedPosition = 1f;
    }

    /// <summary>"1 objet rare, 2 objets communs, 30 minerais, 12 plantes".</summary>
    private static string LeftList(MineLeftAPI behind)
    {
        List<string> parts = new List<string>();
        parts.AddRange(behind.items.GroupBy(item => item.rarity.ToLowerInvariant())
            .OrderByDescending(group => (int)Enum.Parse(typeof(Rarity), group.Key, true))
            .Select(group => ItemCount(group.Key, group.Count())));
        if (behind.ore > 0) parts.Add(L.N("mine.count.ore", behind.ore));
        if (behind.plant > 0) parts.Add(L.N("mine.count.plant", behind.plant));
        return string.Join(", ", parts);
    }

    /// <summary>One line per rarity, one for the materials, then what the size of the boat adds, and the total.</summary>
    private void FillBill(MineBillAPI paid)
    {
        billTitle.text = L.T("mine.bill.title");
        foreach (MineBillLineAPI line in paid.lines)
        {
            string label = line.kind == "rarity"
                ? ItemCount(line.value, line.count)
                : L.N("mine.count.material", line.count);
            AddRow(label + "  x " + UIBuilder.Number(line.price), UIBuilder.Number(line.total));
        }
        if (paid.lines.Count > 0)
        {
            AddRow(L.F("mine.bill.boat", L.T("mine.boat." + paid.boat), L.Decimal(paid.rate / 100.0, "0.##")),
                "+ " + UIBuilder.Number(paid.total - paid.subtotal));
        }
        else
        {
            AddRow(L.T("mine.bill.none"), "0");
        }
        SetRow(totalRow, L.T("mine.bill.total"), L.Money(paid.total));
        totalRow.SetAsLastSibling();
    }

    /// <summary>"2 objets communs".</summary>
    private static string ItemCount(string rarity, int count) =>
        L.F(L.Plural("count.item_rarity", count), count, L.T(L.Plural("rarity." + rarity, count)));

    private void AddRow(string label, string amount)
    {
        RectTransform row = Instantiate(billRow, bill, false);
        row.name = "Row";
        row.gameObject.SetActive(true);
        SetRow(row, label, amount);
        created.Add(row.gameObject);
    }

    private static void SetRow(RectTransform row, string label, string amount)
    {
        Text[] texts = row.GetComponentsInChildren<Text>(true);
        texts[0].text = label;
        texts[1].text = amount;
    }

    // ---------------------------------------------------------------- the layout built by code

    /// <summary>The layout when the prefab is missing; also the starting point of the one of the prefab.</summary>
    public static MineReturnView Build(RectTransform root)
    {
        Text model = UIBuilder.ModelText;
        MineReturnView view = root.gameObject.AddComponent<MineReturnView>();
        Image panel = UIBuilder.ModelPanel;
        UIBuilder.Image(root, panel.sprite, panel.color, true).type = panel.type;

        view.title = UIBuilder.Text(UIBuilder.Child("Title", root, new Vector2(0.06f, 0.915f), new Vector2(0.94f, 0.965f)), model, "", 72, TextAnchor.MiddleCenter);
        view.counters = UIBuilder.Child("Counters", root, new Vector2(0.06f, 0.85f), new Vector2(0.94f, 0.91f));
        view.status = UIBuilder.Text(UIBuilder.Child("Status", root, new Vector2(0.1f, 0.35f), new Vector2(0.9f, 0.7f)), model, "", 52, TextAnchor.MiddleCenter);

        // from top to bottom; the items take the height that the rest leaves
        RectTransform content = UIBuilder.Child("Content", root, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.84f));
        view.content = content.gameObject;
        VerticalLayoutGroup column = content.gameObject.AddComponent<VerticalLayoutGroup>();
        column.spacing = 16f;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        view.itemsTitle = Line("ItemsTitle", content, model, 48, 60f);
        RectTransform viewport = UIBuilder.Child("Items", content, Vector2.zero, Vector2.one);
        LayoutElement itemsHeight = viewport.gameObject.AddComponent<LayoutElement>();
        itemsHeight.minHeight = 230f;
        itemsHeight.flexibleHeight = 1f;
        UIBuilder.Image(viewport, null, new Color(0f, 0f, 0f, 0.25f), true);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform list = UIBuilder.Child("List", viewport, new Vector2(0f, 1f), Vector2.one);
        list.pivot = new Vector2(0.5f, 1f);
        GridLayoutGroup grid = list.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(221f, 221f);
        grid.spacing = new Vector2(12f, 12f);
        grid.padding = new RectOffset(14, 14, 14, 14);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        view.itemsScroll = viewport.gameObject.AddComponent<ScrollRect>();
        view.itemsScroll.content = list;
        view.itemsScroll.viewport = viewport;
        view.itemsScroll.horizontal = false;
        view.itemsScroll.movementType = ScrollRect.MovementType.Clamped;
        view.nothing = UIBuilder.Text(UIBuilder.Child("Nothing", viewport, new Vector2(0.08f, 0.1f), new Vector2(0.92f, 0.9f)), model, "", 50, TextAnchor.MiddleCenter);
        view.nothing.color = Color.white;
        view.left = UIBuilder.Text(UIBuilder.Child("Left", content, Vector2.zero, Vector2.one), model, "", 40, TextAnchor.MiddleLeft);
        // as tall as the text
        view.left.resizeTextForBestFit = false;
        view.left.color = new Color(1f, 0.93f, 0.55f);
        Shadow shadow = view.left.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);

        view.billTitle = Line("BillTitle", content, model, 48, 60f);
        view.bill = UIBuilder.Child("Bill", content, Vector2.zero, Vector2.one);
        UIBuilder.Image(view.bill, null, new Color(1f, 0.96f, 0.85f, 0.95f), false);
        VerticalLayoutGroup rows = view.bill.gameObject.AddComponent<VerticalLayoutGroup>();
        rows.padding = new RectOffset(24, 24, 14, 14);
        rows.childControlWidth = true;
        rows.childControlHeight = true;
        rows.childForceExpandWidth = true;
        rows.childForceExpandHeight = false;
        view.billRow = Row("BillRow", view.bill, model, 38, 54f);
        view.totalRow = Row("TotalRow", view.bill, model, 46, 66f);
        view.money = Line("Money", content, model, 44, 56f);
        view.money.alignment = TextAnchor.MiddleRight;

        // one button is in the middle, two are side by side
        RectTransform buttons = UIBuilder.Child("Buttons", root, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.1f));
        HorizontalLayoutGroup row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 30f;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = true;
        view.retryButton = PanelButton("RetryButton", buttons);
        view.closeButton = PanelButton("CloseButton", buttons);
        return view;
    }

    private static Text Line(string name, RectTransform parent, Text model, int size, float height)
    {
        RectTransform rect = UIBuilder.Child(name, parent, Vector2.zero, Vector2.one);
        LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
        return UIBuilder.Text(rect, model, "", size, TextAnchor.MiddleLeft);
    }

    private static Button PanelButton(string name, RectTransform parent)
    {
        RectTransform rect = UIBuilder.Child(name, parent, Vector2.zero, Vector2.one);
        LayoutElement element = rect.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = 420f;
        return UIBuilder.Button(rect, "", 48, () => { });
    }

    private static RectTransform Row(string name, RectTransform parent, Text model, int size, float height)
    {
        RectTransform row = UIBuilder.Child(name, parent, Vector2.zero, Vector2.one);
        LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
        UIBuilder.Text(UIBuilder.Child("Label", row, Vector2.zero, new Vector2(0.68f, 1f)), model, "", size, TextAnchor.MiddleLeft);
        UIBuilder.Text(UIBuilder.Child("Amount", row, new Vector2(0.68f, 0f), Vector2.one), model, "", size, TextAnchor.MiddleRight);
        return row;
    }
}
