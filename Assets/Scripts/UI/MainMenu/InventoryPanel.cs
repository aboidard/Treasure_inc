using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class InventoryPanel : Panel
{
    public GameObject listObject;
    private List<ObjectPanel> listObjectPanel;
    public GameObject objectPanelPrefab;
    /// <summary>The bar of the list between the items nobody wears and those the other characters wear (prefab WornSeparator).</summary>
    public GameObject wornSeparatorPrefab;
    private GameObject wornSeparator;
    public AutoSelectPanel autoSelectPanel;
    public static InventoryPanel instance;
    public Text title;
    public bool sellMode = false;
    public GameObject sellModeButton;
    public GameObject sellYesButton;
    public GameObject sellNoButton;
    public GameObject autoSelectButton;
    /// <summary>"Meilleur choix", shown while a slot is being filled: equips the item with the best score (see Equipment.Score).</summary>
    public GameObject bestChoiceButton;
    /// <summary>The arrow back to the crew, shown while a slot is being filled.</summary>
    public GameObject cancelButton;
    /// <summary>The tabs of the categories (object "CategoryTabs" of the panel); without them, every item is listed.</summary>
    public InventoryTabs tabs;
    /// <summary>What goes up to the top of the tabs while they are hidden: the list and its scrollbar.</summary>
    public RectTransform[] belowTabs;
    private float[] belowTabsTop;
    // set while the panel lists the items that fit a slot of a character (see ShowForEquip)
    private GameCharacter equipCharacter;
    private int equipSlot;
    private bool equipRequested;
    private GameObject unequipButton;
    private EquipTooltip tooltip;
    private int listPaddingBottom = -1;

    public bool IsEquipMode => equipCharacter != null;

    /// <summary>The choice of an equipment is a part of the crew.</summary>
    public override GameScreen ScreenId => IsEquipMode ? GameScreen.Team : GameScreen.Inventory;

    /// <summary>Opens the plain inventory, unless it is already open.</summary>
    public void OpenInventory()
    {
        if (IsOpen() && !IsEquipMode) return;
        if (IsOpen()) Close();
        Show();
    }

    /// <summary>What was used or received since is shown, if the panel is open.</summary>
    public void RenderIfOpen()
    {
        if (IsOpen() && !IsEquipMode) WillShow();
    }

    public override bool GoBack()
    {
        if (tooltip == null || !tooltip.IsShown) return false;
        tooltip.Hide();
        return true;
    }

    /// <summary>The choice of an equipment closes on the crew it was opened from.</summary>
    public override void Dismiss()
    {
        if (IsEquipMode) CancelEquip();
        else base.Dismiss();
    }

    /// <summary>The line of an item in the list; null when it is not listed.</summary>
    public RectTransform PanelOf(Item item)
    {
        ObjectPanel line = listObjectPanel?.Find(p => p != null && p.item == item);
        return line != null ? line.GetComponent<RectTransform>() : null;
    }

    /// <summary>What an item changes, with the button that equips it; null while it is not shown.</summary>
    public RectTransform TooltipOf(Item item) => tooltip != null && tooltip.IsShownFor(item) ? tooltip.Frame : null;

    /// <summary>The box that selects an item for the sale; null when it is not listed.</summary>
    public RectTransform ToggleOf(Item item)
    {
        ObjectPanel line = listObjectPanel?.Find(p => p != null && p.item == item);
        return line != null ? line.deleteToggle.GetComponent<RectTransform>() : null;
    }

    /// <summary>Whether an item is selected for the sale.</summary>
    public bool IsChecked(Item item)
    {
        ObjectPanel line = listObjectPanel?.Find(p => p != null && p.item == item);
        return line != null && line.deleteToggle.isOn;
    }

    /// <summary>Whether something is selected for the sale.</summary>
    public bool AnyChecked => listObjectPanel != null && listObjectPanel.Exists(line => line != null && line.deleteToggle.isOn);

    /// <summary>The part of the panel where the items are listed.</summary>
    public RectTransform ListArea
    {
        get
        {
            ScrollRect scroll = listObject.GetComponentInParent<ScrollRect>();
            return (RectTransform)(scroll != null ? scroll.transform : listObject.transform);
        }
    }

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
        if (tabs != null) tabs.Selected += category => ChangeCategory();
    }

    /// <summary>The tab of a category; null when the panel has no tabs.</summary>
    public RectTransform TabOf(ItemCategory category) => tabs != null ? tabs.ButtonOf(category) : null;

    /// <summary>Whether the items of a category are listed: those of the open tab.</summary>
    public bool IsListed(ItemCategory category) => tabs == null || IsEquipMode || tabs.Current == category;

    /// <summary>Another tab: only its items stay in the list, and those checked for the sale in the last one are not.</summary>
    private void ChangeCategory()
    {
        foreach (ObjectPanel line in listObjectPanel) line.deleteToggle.isOn = false;
        FilterList();
    }

    /// <summary>Shows the items of the open tab, from the first one.</summary>
    private void FilterList()
    {
        foreach (ObjectPanel line in listObjectPanel)
        {
            line.gameObject.SetActive(IsListed(ItemCategories.Of(line.item)));
        }
        // the bar separates: it is not shown above or below nothing
        if (wornSeparator != null)
        {
            wornSeparator.SetActive(listObjectPanel.Exists(line => line.Wearer == null && line.gameObject.activeSelf)
                && listObjectPanel.Exists(line => line.Wearer != null && line.gameObject.activeSelf));
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(listObject.GetComponent<RectTransform>());
        ScrollRect scroll = listObject.GetComponentInParent<ScrollRect>();
        if (scroll != null)
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    /// <summary>What the inventory lists: the raw materials, then the items.</summary>
    private static List<Item> Listed()
    {
        List<Item> listed = RawMaterial.AsItems(Inventory.Instance.Materials);
        listed.AddRange(Inventory.Instance.Items);
        return listed;
    }

    /// <summary>
    /// The items worn by the characters, listed after the others with the head of who wears them: they can be looked at
    /// and compared, but not sold; only the button of the tooltip takes one from its wearer to equip it. While a slot is
    /// being filled, those of its character are left out.
    /// </summary>
    private IEnumerable<(Item item, GameCharacter wearer)> Worn()
    {
        foreach (GameCharacter character in CharacterManager.Instance.characters)
        {
            if (IsEquipMode && character.num == equipCharacter.num) continue;
            foreach (int slot in character.equipment.Keys.OrderBy(slot => slot))
            {
                yield return (character.equipment[slot], character);
            }
        }
    }

    /// <summary>
    /// The number of items of each tab. The choice of an equipment lists only those of a slot: the tabs are hidden,
    /// and the list takes their place.
    /// </summary>
    private void UpdateTabs()
    {
        if (tabs == null) return;
        if (belowTabsTop == null) belowTabsTop = System.Array.ConvertAll(belowTabs, rect => rect.offsetMax.y);
        RectTransform tabsRect = tabs.GetComponent<RectTransform>();
        for (int i = 0; i < belowTabs.Length; i++)
        {
            RectTransform rect = belowTabs[i];
            rect.offsetMax = new Vector2(rect.offsetMax.x, belowTabsTop[i]);
            if (!IsEquipMode) continue;
            float gap = tabsRect.localPosition.y + tabsRect.rect.yMax - rect.localPosition.y - rect.rect.yMax;
            rect.offsetMax += new Vector2(0f, gap);
        }
        tabs.gameObject.SetActive(!IsEquipMode);
        List<Item> listed = Listed();
        listed.AddRange(Worn().Select(worn => worn.item));
        foreach (ItemCategory category in System.Enum.GetValues(typeof(ItemCategory)))
        {
            tabs.SetCount(category, listed.FindAll(item => ItemCategories.Of(item) == category).Count);
        }
    }
    /// <summary>
    /// Opens the inventory on the items that fit a slot of a character: a click on one of them shows what it
    /// changes compared to the item of the slot (see EquipTooltip), a second click or the button of the tooltip
    /// equips it (only the button for an item another character wears: it is taken from them). The item already in the slot can be taken off with the "Retirer" button, and the arrow at the
    /// bottom goes back to the crew without changing anything.
    /// </summary>
    public void ShowForEquip(GameCharacter character, int slot)
    {
        equipCharacter = character;
        equipSlot = slot;
        equipRequested = true;
        if (IsOpen()) Close();
        Show();
    }

    /// <summary>True when the object panel is one of this list (the loots use the same prefab).</summary>
    public bool OwnsPanel(ObjectPanel objectPanel)
    {
        return listObjectPanel != null && listObjectPanel.Contains(objectPanel);
    }

    /// <summary>A click on an item of the list while a slot is being filled.</summary>
    public void SelectForEquip(ObjectPanel objectPanel)
    {
        if (!IsEquipMode || CharacterManager.Instance.isBusy) return;
        Item item = objectPanel.item;
        if (tooltip == null)
        {
            tooltip = new EquipTooltip(panel.GetComponent<RectTransform>(), UIBuilder.ModelText);
            // the tooltip is not in the list: it would stay where it is while its item moves
            ScrollRect scroll = listObject.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.onValueChanged.AddListener(position => tooltip.Hide());
        }
        if (tooltip.IsShownFor(item))
        {
            // taking the item of another character asks for the button: a second click only closes the tooltip
            if (objectPanel.Wearer != null) tooltip.Hide();
            else EquipItem(item);
            return;
        }
        // the wearer as known now: it may have left on an expedition or come back since the list was made
        GameCharacter wearer = objectPanel.Wearer == null ? null
            : CharacterManager.Instance.Get(objectPanel.Wearer.num) ?? objectPanel.Wearer;
        tooltip.Show(item, equipCharacter.Equipped(equipSlot), objectPanel.GetComponent<RectTransform>(),
            () => EquipItem(item, wearer), wearer);
    }

    /// <summary>Equips the item in the slot the panel was opened for, then goes back to the crew.</summary>
    /// <param name="wearer">the character the item is taken from; null when it is in the inventory</param>
    public void EquipItem(Item item, GameCharacter wearer = null)
    {
        if (!IsEquipMode || CharacterManager.Instance.isBusy) return;
        CharacterManager.Instance.Equip(equipCharacter, equipSlot, item, ok =>
        {
            if (ok) SoundManager.Play(Sfx.Equip);
            else if (wearer != null)
            {
                // the wearer left meanwhile: the next tooltip says so
                if (tooltip != null) tooltip.Hide();
                CharacterManager.Instance.Refresh();
            }
            BackToTeam(ok);
        }, wearer);
    }

    public void UnequipItem()
    {
        if (!IsEquipMode || CharacterManager.Instance.isBusy) return;
        CharacterManager.Instance.Unequip(equipCharacter, equipSlot, ok =>
        {
            if (ok) SoundManager.Play(Sfx.Unequip);
            BackToTeam(ok);
        });
    }

    /// <summary>Goes back to the crew, leaving the slot as it is.</summary>
    public void CancelEquip()
    {
        if (!IsEquipMode || CharacterManager.Instance.isBusy) return;
        TeamPanel.instance.Show();
    }

    private void BackToTeam(bool ok)
    {
        // on an error the message is already shown, and the list stays as it is
        if (!ok || !IsOpen()) return;
        TeamPanel.instance.Show();
    }

    protected override void WillShow()
    {
        // opened from the menu, the panel is the plain inventory again
        if (!equipRequested)
        {
            equipCharacter = null;
            equipSlot = 0;
        }
        equipRequested = false;
        sellMode = false;

        sellModeButton.SetActive(!IsEquipMode);
        sellNoButton.SetActive(false);
        sellYesButton.SetActive(false);
        autoSelectButton.SetActive(false);
        if (tooltip != null) tooltip.Hide();
        //init
        for (int i = 0; i < listObject.transform.childCount; i++)
        {
            Destroy(listObject.transform.GetChild(i).gameObject);
        }

        listObjectPanel = new List<ObjectPanel>();
        foreach (Item item in Listed()) AddLine(item, null);
        AddWornSeparator();
        foreach ((Item item, GameCharacter wearer) in Worn()) AddLine(item, wearer);
        UpdateTitle();
        UpdateTabs();
        UpdateUnequipButton();
        UpdateBestChoiceButton();
        UpdateCancelButton();
        float width = listObject.GetComponent<RectTransform>().rect.width;
        Vector2 newSize = new Vector2(width / 3, width / 3);
        listObject.GetComponent<GridLayoutGroup>().cellSize = newSize;
        FilterList();
    }

    /// <summary>Adds the bar after which the items worn by the characters are listed (see SplitGridLayoutGroup); FilterList shows it.</summary>
    private void AddWornSeparator()
    {
        SplitGridLayoutGroup grid = listObject.GetComponent<SplitGridLayoutGroup>();
        if (grid == null || wornSeparatorPrefab == null) return;
        wornSeparator = Instantiate(wornSeparatorPrefab, listObject.transform);
        grid.Bar = wornSeparator.GetComponent<RectTransform>();
    }

    /// <summary>Adds an item at the end of the list, unless it does not fit the slot being filled.</summary>
    /// <param name="wearer">the character who wears it; null when nobody does</param>
    private void AddLine(Item item, GameCharacter wearer)
    {
        if (IsEquipMode && item.Slot != equipSlot) return;

        ObjectPanel objectPanel = Instantiate(objectPanelPrefab, listObject.transform).GetComponent<ObjectPanel>();
        listObjectPanel.Add(objectPanel);
        objectPanel.SetItem(item);
        objectPanel.ShowWearer(wearer);
        if (!IsEquipMode) return;
        // the stats help to choose, as a click equips the item at once
        objectPanel.itemName.text = item.DisplayName + "\n" + Equipment.Summary(item.stats);
        objectPanel.itemName.resizeTextForBestFit = true;
        objectPanel.itemName.resizeTextMinSize = 10;
        objectPanel.itemName.resizeTextMaxSize = Mathf.Max(objectPanel.itemName.fontSize, 10);
        objectPanel.ShowComparison(Equipment.Verdict(equipCharacter.Equipped(equipSlot)?.stats, item.stats));
    }

    /// <summary>The listed item that beats the one worn the most; null when none beats it (or the list is empty).</summary>
    private Item BestItem()
    {
        if (!IsEquipMode || listObjectPanel == null) return null;
        Item worn = equipCharacter.Equipped(equipSlot);
        int wornScore = Equipment.Score(worn?.stats);
        Item best = null;
        int bestScore = wornScore;
        foreach (ObjectPanel line in listObjectPanel)
        {
            // an item another character wears is never taken without being asked for
            if (line == null || line.item == null || line.Wearer != null) continue;
            int score = Equipment.Score(line.item.stats);
            // on a tie the rarer item wins
            if (score > bestScore || (best != null && score == bestScore && line.item.rarity > best.rarity))
            {
                best = line.item;
                bestScore = score;
            }
        }
        return best;
    }

    /// <summary>"Meilleur choix": equips the best item of the list at once.</summary>
    public void EquipBest()
    {
        Item best = BestItem();
        if (best != null) EquipItem(best);
    }

    /// <summary>The button "Meilleur choix" (object of the scene) is shown while a slot is filled and some item beats the one worn.</summary>
    private void UpdateBestChoiceButton()
    {
        if (bestChoiceButton == null) return;
        bool needed = BestItem() != null;
        if (needed)
        {
            Button button = bestChoiceButton.GetComponent<Button>();
            button.onClick.RemoveListener(EquipBest);
            button.onClick.AddListener(EquipBest);
            Text[] texts = bestChoiceButton.GetComponentsInChildren<Text>(true);
            // the copy of the "auto select" button has its two lines in one text
            if (texts.Length == 1) texts[0].text = L.T("inventory.best1") + "\n" + L.T("inventory.best2");
            else if (texts.Length > 0) texts[0].text = L.T("inventory.best1");
            if (texts.Length > 1) texts[1].text = L.T("inventory.best2");
            // the texts were sized for "Auto" and "Selection": a longer word was cut
            foreach (Text text in texts)
            {
                RectTransform textRect = text.rectTransform;
                textRect.sizeDelta = new Vector2(Mathf.Max(textRect.sizeDelta.x, ((RectTransform)bestChoiceButton.transform).rect.width * 0.9f), textRect.sizeDelta.y);
                if (texts.Length > 1) UIBuilder.FitOneLine(text);
                else
                {
                    // the best fit would cut a word rather than write it smaller
                    text.resizeTextForBestFit = false;
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    float width = ((RectTransform)bestChoiceButton.transform).rect.width * 0.84f;
                    if (text.preferredWidth > width) text.fontSize = Mathf.Max(8, Mathf.FloorToInt(text.fontSize * width / text.preferredWidth));
                }
            }
        }
        bestChoiceButton.SetActive(needed);
    }

    private void UpdateTitle()
    {
        if (!IsEquipMode)
        {
            title.text = L.T(sellMode ? "inventory.sell" : "inventory.title");
            return;
        }
        title.text = L.F(listObjectPanel.Count == 0 ? "inventory.none" : "inventory.choose", Equipment.SlotName(equipSlot));
    }

    /// <summary>"Retirer" takes the place of the sell button while a slot holding an item is being filled.</summary>
    private void UpdateUnequipButton()
    {
        bool needed = IsEquipMode && equipCharacter.Equipped(equipSlot) != null;
        if (unequipButton == null)
        {
            if (!needed) return;
            // same look as the "auto select" button, with its two lines of text
            unequipButton = Instantiate(autoSelectButton, autoSelectButton.transform.parent);
            unequipButton.name = "UnequipButton";
            RectTransform rect = unequipButton.GetComponent<RectTransform>();
            RectTransform place = sellModeButton.GetComponent<RectTransform>();
            rect.anchorMin = place.anchorMin;
            rect.anchorMax = place.anchorMax;
            rect.anchoredPosition = place.anchoredPosition;
            rect.sizeDelta = place.sizeDelta;
            Text[] texts = unequipButton.GetComponentsInChildren<Text>(true);
            if (texts.Length > 0) texts[0].text = L.T("inventory.remove1");
            if (texts.Length > 1) texts[1].text = L.T("inventory.remove2");
            // the texts were sized for "Auto" and "Selection": a longer word was cut ("Reti")
            foreach (Text text in texts)
            {
                RectTransform textRect = text.rectTransform;
                textRect.sizeDelta = new Vector2(Mathf.Max(textRect.sizeDelta.x, rect.rect.width * 0.9f), textRect.sizeDelta.y);
                UIBuilder.FitOneLine(text);
            }
            Button button = unequipButton.GetComponent<Button>();
            // the copy must not open the auto select panel
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(UnequipItem);
        }
        unequipButton.SetActive(needed);
    }

    /// <summary>
    /// The arrow at the bottom of the panel (object "CancelEquipButton" of the scene, left of the tab of the chests),
    /// shown while a slot is being filled: back to the crew without any change. The list keeps some room below its last
    /// row, so that the button never hides an item.
    /// </summary>
    private void UpdateCancelButton()
    {
        GridLayoutGroup grid = listObject.GetComponent<GridLayoutGroup>();
        if (listPaddingBottom < 0) listPaddingBottom = grid.padding.bottom;
        float side = cancelButton.GetComponent<RectTransform>().rect.height;
        grid.padding.bottom = listPaddingBottom + (IsEquipMode ? Mathf.CeilToInt(side * 1.2f) : 0);
        cancelButton.transform.SetAsLastSibling();
        cancelButton.SetActive(IsEquipMode);
    }

    public void ToggleSellMode()
    {
        if (IsEquipMode) return;
        sellMode = !sellMode;
        UpdateTitle();
        sellModeButton.SetActive(!sellModeButton.activeInHierarchy);
        sellNoButton.SetActive(!sellModeButton.activeInHierarchy);
        sellYesButton.SetActive(!sellModeButton.activeInHierarchy);
        autoSelectButton.SetActive(!sellModeButton.activeInHierarchy);
        foreach (ObjectPanel item in listObjectPanel)
        {
            Toggle toggle = item.deleteToggle;
            toggle.isOn = false;
            // the raw materials are not sold, nor what a character wears
            toggle.gameObject.SetActive(!sellModeButton.activeInHierarchy && !item.item.IsMaterial && item.Wearer == null);
        }
    }

    public void SellItems()
    {
        List<Item> listToSell = new List<Item>();
        foreach (ObjectPanel objectPanel in listObjectPanel)
        {
            if (objectPanel.deleteToggle.isOn && objectPanel.Wearer == null)
            {
                listToSell.Add(objectPanel.item);
            }
        }

        if (listToSell.Count == 0) return;
        var cost = 0;
        var nb = 0;
        Inventory.Instance.RemoveItemsAndPersist(listToSell);
        for (int i = 0; i < listToSell.Count; i++)
        {
            Inventory.Instance.AddMoney(listToSell[i].price);
            cost += listToSell[i].price;
            nb++;
        }
        if (nb > 0)
        {
            MessagePanel.instance.DisplayMessage(L.T("inventory.sold.title"), L.F("inventory.sold.body", nb, Coins.Amount(cost)), Sfx.Coins);
            ToggleSellMode();
            Close();
        }
    }
    
    public void ShowAutoSelect()
    {
        autoSelectPanel.ShowAutoSelect();
    }
    /// <summary>Selects the items of these rarities; only those of the open tab.</summary>
    /// <param name="includeEquipable">when false, the items that can be equipped are never selected</param>
    public void AutoSelect(List<Rarity> listRarityAutoSelect, bool includeEquipable = true)
    {
        foreach (ObjectPanel objectPanel in listObjectPanel)
        {
            if (!objectPanel.item.IsMaterial && objectPanel.Wearer == null && IsListed(ItemCategories.Of(objectPanel.item)) && listRarityAutoSelect.Contains(objectPanel.item.rarity) && (includeEquipable || !objectPanel.item.IsEquipable))
            {
                objectPanel.deleteToggle.isOn = true;
            }
            else
            {
                objectPanel.deleteToggle.isOn = false;
            }
        }
    }
}
