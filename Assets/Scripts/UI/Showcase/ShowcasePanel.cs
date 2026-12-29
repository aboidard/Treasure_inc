using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The showcase (ShowcaseManager): its ten places, the equipments and the treasures of the inventory, and what is known
/// of the chosen one, with the button that shows it or takes it back. Everything is laid out in the prefab
/// Resources/Prefabs/ShowcasePanel; the code only fills it, and copies the square of an item. Opened from the treasure
/// room of the hideout (RepaireRooms).
/// </summary>
public class ShowcasePanel : Panel
{
    private const string Prefab = "Prefabs/ShowcasePanel";

    public static ShowcasePanel instance;

    public Text title;
    public Text subtitle;
    public Text hint;
    [Tooltip("In the order of their numbers, from 1")]
    public ShowcaseCell[] places;
    [Tooltip("Equipments, then treasures")]
    public TabBar tabs;
    public Text[] tabLabels;
    public ScrollRect scroll;
    [Tooltip("Copied for each item of the open tab")]
    public ShowcaseCell itemModel;
    public Text empty;

    [Header("The chosen item")]
    public GameObject sheet;
    public ShowcaseCell sheetCell;
    public Text itemName;
    public Text itemKind;
    public Text itemDescription;
    public Button action;
    public Text actionLabel;
    [Tooltip("Instead of the sheet, when nothing is chosen")]
    public Text sheetEmpty;

    private static readonly ItemCategory[] categories = { ItemCategory.Equipment, ItemCategory.Treasure };

    /// <summary>The chosen place, from 1.</summary>
    private int place = 1;
    /// <summary>The item of the inventory that was touched; null while the sheet is about the chosen place.</summary>
    private Item candidate;
    private readonly List<ShowcaseCell> listed = new List<ShowcaseCell>();
    private ShowcaseManager manager;

    /// <summary>Puts the panel of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static ShowcasePanel Create(GameObject crewPanel)
    {
        ShowcasePanel model = Resources.Load<ShowcasePanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no showcase");
            return null;
        }
        RectTransform source = crewPanel.GetComponent<RectTransform>();
        ShowcasePanel created = Instantiate(model, source.parent, false);
        created.name = "ShowcasePanel";
        RectTransform rect = created.GetComponent<RectTransform>();
        rect.anchoredPosition = source.anchoredPosition;
        rect.SetSiblingIndex(source.GetSiblingIndex() + 1);
        // the panels close each other through this list
        List<Panel> panels = UIManager.instance.panels.ToList();
        panels.Add(created);
        UIManager.instance.panels = panels.ToArray();
        return created;
    }

    /// <summary>Opens the showcase on a place; nothing happens with a server that has none.</summary>
    /// <param name="number">from 1; 0 for the first empty place</param>
    public static void OpenAt(int number)
    {
        if (instance == null || !ShowcaseManager.Instance.IsKnown || instance.IsOpen()) return;
        if (number <= 0)
        {
            number = Enumerable.Range(1, ShowcaseManager.Places).FirstOrDefault(n => ShowcaseManager.Instance.At(n) == null);
        }
        instance.place = Mathf.Max(1, number);
        instance.Show();
    }

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    protected override void WillStart()
    {
        title.text = L.T("showcase.title");
        subtitle.text = L.T("showcase.subtitle");
        hint.text = L.T("showcase.hint");
        sheetEmpty.text = L.T("showcase.choose");
        tabLabels[0].text = L.T("inventory.tab.equipment");
        tabLabels[1].text = L.T("inventory.tab.treasure");
        for (int i = 0; i < places.Length; i++)
        {
            int number = i + 1;
            places[i].Bind(() => ChoosePlace(number));
        }
        itemModel.gameObject.SetActive(false);
        tabs.Opened += tab =>
        {
            candidate = null;
            RenderList();
            RenderChoice();
        };
        action.onClick.AddListener(Act);
        manager = ShowcaseManager.Instance;
        manager.Changed += OnShowcaseChanged;
        manager.Refresh();
    }

    private void OnDestroy()
    {
        // not through Instance, which would create a manager while the game is closing
        if (manager != null) manager.Changed -= OnShowcaseChanged;
    }

    private void OnShowcaseChanged()
    {
        if (!IsOpen()) return;
        if (!manager.IsKnown) Close();
        else Render();
    }

    protected override void WillShow()
    {
        candidate = null;
        Render();
        // what the server knows may have changed on another device
        manager.Refresh();
    }

    private void Render()
    {
        for (int i = 0; i < places.Length; i++) places[i].Show(manager.At(i + 1));
        RenderList();
        RenderChoice();
    }

    private static IEnumerable<Item> Owned(ItemCategory category) =>
        Inventory.Instance.Items.Where(item => ItemCategories.Of(item) == category);

    /// <summary>The items of the open tab, the finest first.</summary>
    private void RenderList()
    {
        for (int i = 0; i < categories.Length; i++) tabs.SetCount(i, Owned(categories[i]).Count());
        List<Item> items = Owned(categories[tabs.Index]).OrderByDescending(item => (int)item.rarity)
            .ThenByDescending(item => item.price).ThenBy(item => item.id).ToList();
        if (candidate != null && !items.Contains(candidate)) candidate = null;
        // the squares are kept from one list to the next: there may be hundreds of them
        for (int i = listed.Count; i < items.Count; i++)
        {
            ShowcaseCell cell = Instantiate(itemModel, itemModel.transform.parent, false);
            cell.Bind(() => ChooseItem(cell.Item));
            listed.Add(cell);
        }
        for (int i = 0; i < listed.Count; i++)
        {
            listed[i].gameObject.SetActive(i < items.Count);
            if (i < items.Count) listed[i].Show(items[i]);
        }
        empty.text = L.T(tabs.Index == 0 ? "showcase.none.equipment" : "showcase.none.treasure");
        empty.gameObject.SetActive(items.Count == 0);
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
    }

    private void ChoosePlace(int number)
    {
        place = number;
        candidate = null;
        RenderChoice();
    }

    private void ChooseItem(Item item)
    {
        candidate = item;
        RenderChoice();
    }

    /// <summary>What is chosen, and the sheet: the item touched in the list, or else the one of the chosen place.</summary>
    private void RenderChoice()
    {
        for (int i = 0; i < places.Length; i++) places[i].Select(i + 1 == place);
        foreach (ShowcaseCell cell in listed) cell.Select(candidate != null && cell.Item == candidate);

        Item item = candidate != null ? candidate : manager.At(place);
        sheet.SetActive(item != null);
        sheetEmpty.gameObject.SetActive(item == null);
        if (item == null) return;
        sheetCell.Show(item);
        itemName.text = item.GetColoredName();
        itemKind.text = Kind(item);
        itemDescription.text = item.DisplayDescription;
        actionLabel.text = L.T(candidate != null ? "showcase.expose" : "showcase.remove");
    }

    private static string Kind(Item item)
    {
        string rarity = L.T("rarity." + item.rarity.ToString().ToLowerInvariant() + ".one");
        return item.IsEquipable ? Equipment.SlotName(item.Slot) + ", " + rarity : L.F("showcase.treasure", rarity);
    }

    private void Act()
    {
        if (manager.IsBusy) return;
        if (candidate != null)
        {
            Item exposed = candidate;
            manager.Expose(place, exposed, ok =>
            {
                if (!ok) return;
                candidate = null;
                RenderChoice();
                SoundManager.Play(Sfx.RareItem);
            });
        }
        else if (manager.At(place) != null)
        {
            manager.Remove(place, ok =>
            {
                if (ok) SoundManager.Play(Sfx.PanelClose);
            });
        }
    }
}
