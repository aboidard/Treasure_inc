using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The forge, in three tabs: the ingots made of ore, the cloth made of plants, and the ordinary items of the inventory
/// whose icon shows an equipment (a ring, a helmet, a sword... see Equipment.CanForge: potions, books or herbs are not
/// listed), each with the gold, the ingots and the cloth the forge asks to make it an equipment. A click on "Forger" asks
/// for a confirmation; the player then taps the item to forge it (ForgeAnvil), and the equipment it became is shown with
/// its stats (LootPanel, ItemInfoPanel). Its slot is the one its icon shows; the server draws its stats from the rarity
/// of the item, and sets the prices (ForgeManager).
/// Everything is laid out in the prefab Resources/Prefabs/ForgePanel, the models of the lines too (ItemRowModel and
/// RefineRowModel); the code only fills it. It is a screen of the tab "Stock" (Navigation).
/// </summary>
public class ForgePanel : Panel
{
    public static ForgePanel instance;

    /// <summary>The tabs, in the order of the prefab.</summary>
    private enum Tab { Ingots, Cloth, Items }

    private const string Prefab = "Prefabs/ForgePanel";
    private const int revealSparks = 40;
    private static readonly Color fireColor = new Color(1f, 0.55f, 0.1f);

    [Header("Laid out in the prefab")]
    public Text title;
    public Text subtitle;
    public Text hint;
    public Text empty;
    public TabBar tabs;
    public Text[] tabLabels;
    public ScrollRect scroll;
    public RectTransform content;
    public ForgeRow itemRowModel;
    public ForgeRow refineRowModel;

    [Header("The confirmation, then the item to tap, over the list")]
    public RectTransform overlay;
    public Image overlayIcon;
    public RectTransform overlayIconRect;
    public Image overlayGlow;
    public Text overlayTitle;
    public Text overlayText;
    public GameObject confirmButtons;
    public Button confirmButton;
    public Button cancelButton;
    public ForgeAnvil anvil;

    private Item chosen;
    // from the confirmation to the forged item
    private bool striking;
    // the server was asked: the forge goes to its end
    private bool forging;

    /// <summary>Creates the panel next to the crew panel, from its prefab.</summary>
    public static ForgePanel Create(GameObject crewPanel)
    {
        RectTransform source = crewPanel.GetComponent<RectTransform>();
        ForgePanel model = Resources.Load<ForgePanel>(Prefab);
        ForgePanel forge;
        if (model != null)
        {
            forge = Instantiate(model, source.parent, false);
            forge.name = "ForgePanel";
        }
        else
        {
            Debug.LogWarning("Resources/" + Prefab + " not found : the forge is built by code");
            forge = Build(crewPanel);
        }
        // like the other panels, it waits out of the screen until it is opened
        RectTransform rect = forge.GetComponent<RectTransform>();
        rect.anchoredPosition = source.anchoredPosition;
        rect.SetSiblingIndex(source.GetSiblingIndex() + 1);

        return forge;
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
        title.text = L.T("menu.forge");
        tabLabels[(int)Tab.Ingots].text = L.T("forge.tab.ingots");
        tabLabels[(int)Tab.Cloth].text = L.T("forge.tab.cloth");
        tabLabels[(int)Tab.Items].text = L.T("forge.tab.items");
        tabs.Opened += tab =>
        {
            SoundManager.Play(Sfx.Tick);
            Render();
        };
        overlayGlow.sprite = FxSprites.Soft;
        ForgeRow.SetButton(confirmButton, L.T("forge.button"), true, Confirm);
        ForgeRow.SetButton(cancelButton, L.T("common.cancel"), true, HideOverlay);
        itemRowModel.gameObject.SetActive(false);
        refineRowModel.gameObject.SetActive(false);
        overlay.gameObject.SetActive(false);
        // a tap that misses the item does not take it off the anvil: only the Back key does
        TouchBeside.Closes(overlay.gameObject, () =>
        {
            if (!striking) GoBack();
        });
        anvil.Forged += () => StartCoroutine(Forge(chosen));
    }

    public override GameScreen ScreenId => GameScreen.Forge;

    public override bool GoBack()
    {
        if (overlay == null || !overlay.gameObject.activeSelf) return false;
        // nothing is paid before the last blow
        if (!forging) HideOverlay();
        return true;
    }

    /// <summary>Opens the panel, unless it is already open.</summary>
    public void OpenForge()
    {
        if (!IsOpen()) Show();
    }

    protected override void WillShow()
    {
        // a forge interrupted by another panel: its result is already in the inventory
        HideOverlay();
        Render();
        if (ForgeManager.Instance.costs == null)
        {
            ForgeManager.Instance.LoadCosts(ok =>
            {
                if (!IsOpen()) return;
                if (ok) Render();
                else empty.text = L.T("forge.closed");
            });
        }
    }

    void Update()
    {
        if (overlay.gameObject.activeSelf && !striking)
        {
            // the fire of the forge breathes while the user chooses
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
            overlayGlow.rectTransform.localScale = Vector3.one * pulse;
        }
    }

    /// <summary>Fills the list of the open tab, from its top or from where it is.</summary>
    private void Render(bool toTop = true)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            GameObject row = content.GetChild(i).gameObject;
            if (row == itemRowModel.gameObject || row == refineRowModel.gameObject) continue;
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            row.SetActive(false);
            Destroy(row);
        }
        Coins.Write(subtitle, L.F("forge.gold", Coins.Amount(Inventory.Instance.CurrentMoney)));

        List<Item> forgeable = Inventory.Instance.Items
            .Where(Equipment.CanForge)
            .OrderByDescending(item => (int)item.rarity)
            .ThenBy(item => item.DisplayName)
            .ToList();
        List<string> ores = RawMaterial.KeysOf(RawMaterial.Ore, RawMaterial.Grades).ToList();
        List<string> plants = RawMaterial.KeysOf(RawMaterial.Plant, RawMaterial.Plants).ToList();
        // what can be made now
        tabs.SetCount((int)Tab.Ingots, ores.Sum(ForgeManager.Instance.CanMake));
        tabs.SetCount((int)Tab.Cloth, plants.Sum(ForgeManager.Instance.CanMake));
        tabs.SetCount((int)Tab.Items, forgeable.Count);

        Tab open = (Tab)tabs.Index;
        int refining = ForgeManager.Instance.refining;
        hint.text = open == Tab.Ingots ? L.F("forge.hint.ingots", refining)
            : open == Tab.Cloth ? L.F("forge.hint.cloth", refining) : L.T("forge.hint");
        bool priced = ForgeManager.Instance.costs != null;
        empty.text = !priced ? L.T("forge.loading")
            : open == Tab.Items && forgeable.Count == 0 ? L.T("forge.empty") : "";
        if (!priced) return;

        if (open == Tab.Items)
        {
            foreach (Item item in forgeable) FillItem(NewRow(itemRowModel), item);
        }
        else
        {
            foreach (string material in open == Tab.Ingots ? ores : plants) FillRefining(NewRow(refineRowModel), material);
        }
        if (!toTop) return;
        scroll.StopMovement();
        content.anchoredPosition = Vector2.zero;
    }

    private ForgeRow NewRow(ForgeRow model)
    {
        ForgeRow row = Instantiate(model, content, false);
        row.gameObject.SetActive(true);
        return row;
    }

    /// <summary>An item: its name, its rarity, the gold and the materials it takes.</summary>
    private void FillItem(ForgeRow row, Item item)
    {
        row.Show(item.graphics, item.GetColoredName(), RarityLabel(item), item.rarity);
        int cost = ForgeManager.Instance.CostOf(item);
        row.ShowCost(cost >= 0 ? L.F("forge.cost", Coins.Amount(cost)) : L.T("forge.unknown_price"),
            cost >= 0 && Inventory.Instance.CurrentMoney >= cost);
        row.ShowIngredients(ForgeManager.Instance.RecipeOf(item));
        ForgeRow.SetButton(row.makeButton, L.T("forge.button"), cost >= 0, () => AskConfirmation(item));
    }

    /// <summary>An ingot or a cloth: how many the user has, and what it is made of.</summary>
    private void FillRefining(ForgeRow row, string material)
    {
        bool cloth = RawMaterial.Family(material) == RawMaterial.Plant;
        string made = RawMaterial.Refined(material);
        Rarity rarity = RawMaterial.RarityOf(made);
        row.Show(RawMaterial.SpriteOf(made),
            "<color=" + Item.getRarityColorString(rarity) + ">" + RawMaterial.DisplayName(made) + "</color>",
            RawMaterial.DisplayName(material), rarity);
        row.ShowCost(L.F("forge.owned", UIBuilder.Number(Inventory.Instance.Materials.Of(made))), true);
        row.ShowIngredients(new Dictionary<string, int> { { material, ForgeManager.Instance.refining } });
        int most = ForgeManager.Instance.CanMake(material);
        ForgeRow.SetButton(row.makeButton, L.T(cloth ? "forge.weave_one" : "forge.make_one"), most >= 1, () => Refine(material, 1));
        row.makeAllButton.gameObject.SetActive(most > 1);
        ForgeRow.SetButton(row.makeAllButton, L.F(cloth ? "forge.weave_all" : "forge.make_all", UIBuilder.Number(most)), true,
            () => Refine(material, most));
    }

    private void Refine(string material, int count)
    {
        if (striking || ForgeManager.Instance.isBusy) return;
        SoundManager.Play(Sfx.Hit);
        ForgeManager.Instance.Refine(material, count, made =>
        {
            if (made) SoundManager.Play(Sfx.RevealCommon);
            if (IsOpen()) Render(false);
        });
    }

    private static string RarityLabel(Item item)
    {
        string name = Gift.RarityName(ForgeManager.RarityKey(item.rarity), false) ?? item.rarity.ToString();
        return char.ToUpper(name[0]) + name.Substring(1);
    }

    // ---- the confirmation and the strikes of the forge

    private void AskConfirmation(Item item)
    {
        if (striking || ForgeManager.Instance.isBusy) return;
        int cost = ForgeManager.Instance.CostOf(item);
        if (cost < 0) return;
        if (Inventory.Instance.CurrentMoney < cost)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.no_gold.title"),
                L.F("forge.poor", Coins.Amount(cost), UIBuilder.Number(Inventory.Instance.CurrentMoney))
                + "\n" + L.T("forge.poor_hint"));
            return;
        }
        if (!ForgeManager.Instance.HasMaterialsFor(item))
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("forge.error.materials"));
            return;
        }
        chosen = item;
        overlayTitle.text = item.GetColoredName();
        overlayIcon.sprite = item.graphics;
        overlayIconRect.localScale = Vector3.one;
        overlayIconRect.localRotation = Quaternion.identity;
        overlayGlow.color = fireColor;
        Coins.Write(overlayText, L.F("forge.confirm", Price(item, cost)) + "\n"
            + L.F("forge.confirm_hint", RarityLabel(item).ToLowerInvariant()));
        confirmButtons.SetActive(true);
        overlay.gameObject.SetActive(true);
        overlay.SetAsLastSibling();
        SoundManager.Play(Sfx.PanelOpen);
    }

    /// <summary>"20 000 (the icon of the gold) + 2 x Lingot de cuivre".</summary>
    private static string Price(Item item, int cost)
    {
        IEnumerable<string> materials = ForgeManager.Instance.RecipeOf(item)
            .Select(material => UIBuilder.Number(material.Value) + " x " + RawMaterial.DisplayName(material.Key));
        return string.Join(" + ", new[] { Coins.Amount(cost) }.Concat(materials));
    }

    /// <summary>Cancels the confirmation, or forgets strikes interrupted when the panel was closed.</summary>
    private void HideOverlay()
    {
        StopAllCoroutines();
        CloseOverlay();
    }

    private void CloseOverlay()
    {
        striking = false;
        forging = false;
        chosen = null;
        if (anvil != null) anvil.gameObject.SetActive(false);
        if (overlay != null) overlay.gameObject.SetActive(false);
    }

    private void Confirm()
    {
        if (chosen == null || striking || ForgeManager.Instance.isBusy) return;
        striking = true;
        confirmButtons.SetActive(false);
        overlayText.text = L.T("forge.tap");
        anvil.Begin(overlayIconRect, overlayGlow.rectTransform);
    }

    /// <summary>
    /// The last blow was struck: the server forges the item, then the fire flares up and the equipment is shown.
    /// </summary>
    private IEnumerator Forge(Item item)
    {
        forging = true;
        overlayText.text = L.T("forge.heating");

        bool answered = false;
        Item made = null;
        ForgeManager.Instance.Forge(item, result =>
        {
            answered = true;
            made = result;
        });
        while (!answered || anvil.IsShaking) yield return null;
        anvil.End();

        if (made == null)
        {
            // the message of the error is already shown
            CloseOverlay();
            Render();
            yield break;
        }

        // the equipment comes out of the fire, in the color of its rarity
        overlayIcon.sprite = made.graphics;
        overlayTitle.text = made.GetColoredName();
        overlayText.text = "<b>" + Equipment.SlotName(made.Slot) + "</b>";
        Color rarityColor = Item.getRarityColor(made.rarity);
        overlayGlow.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.9f);
        SoundManager.Play(RevealSound(made.rarity));
        anvil.sparks.Burst(revealSparks);
        float flashStart = Time.unscaledTime;
        while (Time.unscaledTime - flashStart < 0.6f)
        {
            float t = (Time.unscaledTime - flashStart) / 0.6f;
            overlayGlow.rectTransform.localScale = Vector3.one * (1f + 1.2f * t);
            overlayIconRect.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }

        CloseOverlay();
        Render();
        TeamPanel.instance.RenderIfOpen();
        LootPanel.instance.ShowItems(L.T("forge.done"), new List<Item> { made });
        // its stats, above the list of the items
        ItemInfoPanel.instance.ShowItemInfo(made);
    }

    private static Sfx RevealSound(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Legendary: return Sfx.RevealLegend;
            case Rarity.Epic: return Sfx.RevealEpic;
            case Rarity.Rare: return Sfx.RevealRare;
            default: return Sfx.RevealCommon;
        }
    }

    // ---- the layout of the prefab, also used when the prefab is missing

    /// <summary>Builds the panel with the frame and the size of the crew panel, as it was first saved in the prefab.</summary>
    public static ForgePanel Build(GameObject crewPanel)
    {
        RectTransform source = crewPanel.GetComponent<RectTransform>();
        RectTransform root = UIBuilder.Child("ForgePanel", source.parent, source.anchorMin, source.anchorMax);
        root.pivot = source.pivot;
        root.sizeDelta = source.sizeDelta;
        UIBuilder.Panel(root, true);
        ForgePanel forge = root.gameObject.AddComponent<ForgePanel>();
        forge.panel = root.gameObject;
        forge.BuildLayout(root);
        return forge;
    }

    private static Text Label(string name, Transform parent, Vector2 min, Vector2 max, int size, TextAnchor alignment) =>
        UIBuilder.Text(UIBuilder.Child(name, parent, min, max), UIBuilder.ModelText, "", size, alignment);

    private void BuildLayout(RectTransform root)
    {
        title = Label("Title", root, new Vector2(0.06f, 0.925f), new Vector2(0.94f, 0.985f), 73, TextAnchor.MiddleCenter);
        subtitle = Label("Subtitle", root, new Vector2(0.05f, 0.885f), new Vector2(0.95f, 0.925f), 40, TextAnchor.MiddleCenter);

        // the tabs of the inventory, with other icons
        InventoryTabs model = InventoryPanel.instance.tabs;
        GameObject bar = Instantiate(model.gameObject, root, false);
        bar.name = "Tabs";
        InventoryTabs copied = bar.GetComponent<InventoryTabs>();
        tabs = bar.AddComponent<TabBar>();
        tabs.tabs = copied.tabs;
        tabs.closedIconAlpha = copied.closedIconAlpha;
        tabs.firstTab = (int)Tab.Items;
        DestroyImmediate(copied);
        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0.04f, 0.805f);
        barRect.anchorMax = new Vector2(0.96f, 0.88f);
        barRect.offsetMin = barRect.offsetMax = Vector2.zero;
        string[] names = { "IngotsTab", "ClothTab", "ItemsTab" };
        ItemManager items = FindObjectOfType<ItemManager>(true);
        // an ingot, a cotton flower, a helmet
        int[] icons = { 67, 168, 117 };
        tabLabels = new Text[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            tabs.tabs[i].button.name = names[i];
            tabs.tabs[i].icon.sprite = items.sprites[icons[i]];
            tabLabels[i] = tabs.tabs[i].button.transform.Find("Label").GetComponent<Text>();
        }

        // the transparent image takes the drags that scroll the list
        RectTransform viewport = UIBuilder.Child("Viewport", root, new Vector2(0.04f, 0.09f), new Vector2(0.96f, 0.795f));
        UIBuilder.Image(viewport, null, new Color(0f, 0f, 0f, 0f), true);
        viewport.gameObject.AddComponent<RectMask2D>();
        // as wide as the viewport, as high as its lines, hanging from the top
        content = UIBuilder.Child("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = 12f;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        itemRowModel = BuildRow("ItemRowModel", false);
        refineRowModel = BuildRow("RefineRowModel", true);

        empty = Label("Empty", root, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f), 44, TextAnchor.MiddleCenter);
        hint = Label("Hint", root, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.08f), 30, TextAnchor.MiddleCenter);
        BuildOverlay(root);
    }

    private ForgeRow BuildRow(string name, bool refining)
    {
        RectTransform rect = UIBuilder.Child(name, content, Vector2.zero, Vector2.one);
        rect.gameObject.AddComponent<LayoutElement>().preferredHeight = 240f;
        UIBuilder.Skinned(rect, SkinSprite.Row, false);
        ForgeRow row = rect.gameObject.AddComponent<ForgeRow>();
        RectTransform frame = UIBuilder.Child("Frame", rect, new Vector2(0.015f, 0.12f), new Vector2(0.2f, 0.88f));
        row.frame = UIBuilder.Image(frame, null, Color.white, false);
        SkinImage.Set(row.frame, SkinSprite.RarityFrame, true);
        row.icon = UIBuilder.Image(UIBuilder.Child("Icon", frame, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f)), null, Color.white, false);
        row.icon.preserveAspect = true;
        row.title = Label("Title", rect, new Vector2(0.22f, 0.73f), new Vector2(0.73f, 0.97f), 40, TextAnchor.MiddleLeft);
        row.detail = Label("Detail", rect, new Vector2(0.22f, 0.54f), new Vector2(0.73f, 0.73f), 30, TextAnchor.MiddleLeft);
        row.cost = Label("Cost", rect, new Vector2(0.22f, 0.34f), new Vector2(0.73f, 0.54f), 32, TextAnchor.MiddleLeft);
        row.ingredients = new ForgeRow.Ingredient[refining ? 1 : 2];
        for (int i = 0; i < row.ingredients.Length; i++)
        {
            RectTransform slot = UIBuilder.Child("Ingredient" + (i + 1), rect, new Vector2(0.22f + 0.26f * i, 0.04f), new Vector2(0.47f + 0.26f * i, 0.34f));
            Image icon = UIBuilder.Image(UIBuilder.Child("Icon", slot, Vector2.zero, new Vector2(0.32f, 1f)), null, Color.white, false);
            icon.preserveAspect = true;
            row.ingredients[i] = new ForgeRow.Ingredient
            {
                root = slot.gameObject,
                icon = icon,
                count = Label("Count", slot, new Vector2(0.36f, 0f), Vector2.one, 34, TextAnchor.MiddleLeft)
            };
        }
        row.makeButton = UIBuilder.Button(UIBuilder.Child("Make", rect, new Vector2(0.75f, refining ? 0.53f : 0.25f), new Vector2(0.98f, refining ? 0.93f : 0.75f)), "", 40, () => { });
        if (refining)
        {
            row.makeAllButton = UIBuilder.Button(UIBuilder.Child("MakeAll", rect, new Vector2(0.75f, 0.07f), new Vector2(0.98f, 0.47f)), "", 40, () => { });
        }
        rect.gameObject.SetActive(false);
        return row;
    }

    private void BuildOverlay(Transform root)
    {
        overlay = UIBuilder.Child("Confirm", root, Vector2.zero, Vector2.one);
        // dark, and it takes every click made outside of its box
        UIBuilder.Image(overlay, null, new Color(0f, 0f, 0f, 0.7f), true);
        RectTransform box = UIBuilder.Child("Box", overlay, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.72f));
        UIBuilder.Panel(box, true);
        overlayTitle = Label("Title", box, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.96f), 52, TextAnchor.MiddleCenter);
        // the item on the fire of the forge
        RectTransform fire = UIBuilder.Child("Fire", box, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(300f, 300f));
        overlayGlow = UIBuilder.Image(fire, null, fireColor, false);
        overlayIconRect = UIBuilder.Child("Icon", box, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(170f, 170f));
        overlayIcon = UIBuilder.Image(overlayIconRect, null, Color.white, false);
        overlayIcon.preserveAspect = true;
        overlayText = Label("Text", box, new Vector2(0.06f, 0.2f), new Vector2(0.94f, 0.46f), 36, TextAnchor.MiddleCenter);
        RectTransform buttons = UIBuilder.Child("Buttons", box, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.18f));
        confirmButtons = buttons.gameObject;
        confirmButton = UIBuilder.Button(UIBuilder.Child("Yes", buttons, new Vector2(0f, 0f), new Vector2(0.47f, 1f)), "", 40, () => { });
        cancelButton = UIBuilder.Button(UIBuilder.Child("No", buttons, new Vector2(0.53f, 0f), new Vector2(1f, 1f)), "", 40, () => { });
        BuildAnvil(box);
        overlay.gameObject.SetActive(false);
    }

    /// <summary>What the player taps, the sparks and the bar, over the item of the box.</summary>
    public void BuildAnvil(Transform box)
    {
        RectTransform root = UIBuilder.Child("Anvil", box, Vector2.zero, Vector2.one);
        anvil = root.gameObject.AddComponent<ForgeAnvil>();
        // larger than the item, for the thumbs
        RectTransform zone = UIBuilder.Child("TapZone", root, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(460f, 380f));
        UIBuilder.Image(zone, null, new Color(0f, 0f, 0f, 0f), true);
        anvil.sparks = UIBuilder.Child("Sparks", root, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(100f, 100f))
            .gameObject.AddComponent<HammerSparks>();
        anvil.sparks.raycastTarget = false;
        RectTransform bar = UIBuilder.Child("Bar", root, new Vector2(0.12f, 0.1f), new Vector2(0.88f, 0.16f));
        SkinText.Set(UIBuilder.Image(bar, null, Color.white, false), SkinColor.Groove);
        anvil.bar = bar.gameObject;
        anvil.fill = UIBuilder.Child("Fill", bar, Vector2.zero, Vector2.one);
        UIBuilder.Image(anvil.fill, null, fireColor, false);
        root.gameObject.SetActive(false);
    }
}
