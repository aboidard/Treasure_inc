using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The forge: the ordinary items of the inventory (those that cannot be equipped) whose icon shows an equipment (a
/// ring, a helmet, a sword... see Equipment.CanForge: potions, books or herbs are not listed), each with what the forge
/// asks to make it an equipment. A click on "Forger" asks for a confirmation; the forge then strikes the item, and the
/// equipment it became is shown with its stats (LootPanel, ItemInfoPanel). Its slot is the one its icon shows; the
/// server draws its stats from the rarity of the item, and sets the prices (ForgeManager).
/// The scene has no such panel: it is built by code with the frame of the crew panel (see Create), and opened from
/// the menu of the crew (CrewMenu).
/// </summary>
public class ForgePanel : Panel
{
    public static ForgePanel instance;

    private const float rowHeight = 190f;
    private const float rowGap = 12f;
    // the forge strikes for this long at least, even when the server answers at once
    private const float minStrikeDuration = 1.2f;
    private const float strikePeriod = 0.3f;
    private static readonly Color rowColor = new Color(0f, 0f, 0f, 0.3f);
    private static readonly Color costColor = new Color(1f, 0.88f, 0.45f);
    private static readonly Color tooDearColor = new Color(1f, 0.45f, 0.4f);
    private static readonly Color shadeColor = new Color(0f, 0f, 0f, 0.7f);
    private static readonly Color fireColor = new Color(1f, 0.55f, 0.1f);

    private Text subtitle;
    private RectTransform content;
    private Text empty;

    // the confirmation, then the strikes of the forge, over the list
    private RectTransform overlay;
    private Image overlayIcon;
    private RectTransform overlayIconRect;
    private Image overlayGlow;
    private Text overlayTitle;
    private Text overlayText;
    private GameObject confirmButtons;
    private Item chosen;
    private bool striking;

    /// <summary>Creates the panel next to the crew panel, with its place, its size and its frame.</summary>
    public static ForgePanel Create(GameObject crewPanel)
    {
        RectTransform source = crewPanel.GetComponent<RectTransform>();
        GameObject created = new GameObject("ForgePanel", typeof(RectTransform));
        RectTransform rect = created.GetComponent<RectTransform>();
        rect.SetParent(source.parent, false);
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.sizeDelta = source.sizeDelta;
        // like the other panels, it waits out of the screen until it is opened
        rect.anchoredPosition = source.anchoredPosition;
        rect.SetSiblingIndex(source.GetSiblingIndex() + 1);

        Image frame = crewPanel.GetComponent<Image>();
        Image image = UIBuilder.Image(rect, frame.sprite, frame.color, true);
        image.type = frame.type;

        ForgePanel forge = created.AddComponent<ForgePanel>();
        forge.panel = created;
        // the panels close each other through this list
        List<Panel> panels = UIManager.instance.panels.ToList();
        panels.Add(forge);
        UIManager.instance.panels = panels.ToArray();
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
        Transform root = panel.transform;
        Text model = UIBuilder.ModelText;

        UIBuilder.Text(UIBuilder.Child("Title", root, new Vector2(0.06f, 0.925f), new Vector2(0.94f, 0.985f)),
            model, "Forge", 73, TextAnchor.MiddleCenter);
        subtitle = UIBuilder.Text(UIBuilder.Child("Subtitle", root, new Vector2(0.05f, 0.875f), new Vector2(0.95f, 0.92f)),
            model, "", 40, TextAnchor.MiddleCenter);

        // the transparent image takes the drags that scroll the list
        RectTransform viewport = UIBuilder.Child("Viewport", root, new Vector2(0.04f, 0.09f), new Vector2(0.96f, 0.865f));
        UIBuilder.Image(viewport, null, new Color(0f, 0f, 0f, 0f), true);
        viewport.gameObject.AddComponent<RectMask2D>();
        // as wide as the viewport, as high as its items, hanging from the top
        content = UIBuilder.Child("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.spacing = rowGap;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        empty = UIBuilder.Text(UIBuilder.Child("Empty", root, new Vector2(0.1f, 0.4f), new Vector2(0.9f, 0.6f)),
            model, "", 44, TextAnchor.MiddleCenter);

        UIBuilder.Text(UIBuilder.Child("Hint", root, new Vector2(0.05f, 0.025f), new Vector2(0.95f, 0.075f)),
            model, "Seuls les objets en forme d'équipement se forgent. Leurs caractéristiques dépendent du hasard et de leur rareté.",
            30, TextAnchor.MiddleCenter);

        BuildOverlay(root);
    }

    /// <summary>Opens the panel, unless it is already open.</summary>
    public void OpenForge()
    {
        if (!IsOpen()) Show();
    }

    protected override void WillShow()
    {
        UIManager.instance.setCameraPosition(CameraMovement.POSITION_CREW);
        // a forge interrupted by another panel: its result is already in the inventory
        HideOverlay();
        Render();
        if (ForgeManager.Instance.costs == null)
        {
            ForgeManager.Instance.LoadCosts(ok =>
            {
                if (!IsOpen()) return;
                if (ok) Render();
                else empty.text = "La forge est fermée pour le moment, réessayez plus tard.";
            });
        }
    }

    void Update()
    {
        if (overlayGlow != null && overlay.gameObject.activeSelf && !striking)
        {
            // the fire of the forge breathes while the user chooses
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
            overlayGlow.rectTransform.localScale = Vector3.one * pulse;
        }
    }

    /// <summary>The ordinary items of the inventory that look like an equipment, the rarest first, with their price.</summary>
    private void Render()
    {
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            content.GetChild(i).gameObject.SetActive(false);
            Destroy(content.GetChild(i).gameObject);
        }
        subtitle.text = "Votre or : " + UIBuilder.Number(Inventory.Instance.CurrentMoney) + " pièces";

        List<Item> forgeable = Inventory.Instance.Items
            .Where(Equipment.CanForge)
            .OrderByDescending(item => (int)item.rarity)
            .ThenBy(item => item.name)
            .ToList();
        bool priced = ForgeManager.Instance.costs != null;
        empty.text = !priced ? "Chargement des prix..."
            : forgeable.Count == 0 ? "Aucun objet à forger dans votre inventaire : seuls les anneaux, amulettes, gemmes, armes et pièces d'armure se forgent." : "";
        if (!priced) return;

        foreach (Item item in forgeable)
        {
            RectTransform row = UIBuilder.Child("Item" + item.id, content, Vector2.zero, Vector2.one);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = rowHeight;
            FillRow(row, item);
        }
        // back to the top
        content.anchoredPosition = Vector2.zero;
    }

    /// <summary>An item: its picture in the color of its rarity, its name, its rarity, its price and the button.</summary>
    private void FillRow(RectTransform row, Item item)
    {
        UIBuilder.Image(row, null, rowColor, false);
        Text model = UIBuilder.ModelText;
        Color rarityColor = Item.getRarityColor(item.rarity);

        RectTransform frame = UIBuilder.Child("Frame", row, new Vector2(0.015f, 0.08f), new Vector2(0.19f, 0.92f));
        UIBuilder.Image(frame, null, new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.35f), false);
        Image icon = UIBuilder.Image(UIBuilder.Child("Icon", frame, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f)),
            item.graphics, Color.white, false);
        icon.preserveAspect = true;

        UIBuilder.Text(UIBuilder.Child("Name", row, new Vector2(0.22f, 0.55f), new Vector2(0.72f, 0.95f)),
            model, item.GetColoredName(), 40, TextAnchor.MiddleLeft);
        Text rarity = UIBuilder.Text(UIBuilder.Child("Rarity", row, new Vector2(0.22f, 0.3f), new Vector2(0.72f, 0.55f)),
            model, RarityLabel(item), 30, TextAnchor.MiddleLeft);
        rarity.color = Color.white;

        int cost = ForgeManager.Instance.CostOf(item);
        bool affordable = cost >= 0 && Inventory.Instance.CurrentMoney >= cost;
        Text price = UIBuilder.Text(UIBuilder.Child("Cost", row, new Vector2(0.22f, 0.05f), new Vector2(0.72f, 0.3f)),
            model, cost >= 0 ? "Coût : " + UIBuilder.Number(cost) + " pièces" : "Prix inconnu", 32, TextAnchor.MiddleLeft);
        price.color = affordable ? costColor : tooDearColor;

        Button forge = UIBuilder.Button(UIBuilder.Child("Forge", row, new Vector2(0.75f, 0.2f), new Vector2(0.98f, 0.8f)),
            "Forger", 40, () => AskConfirmation(item));
        forge.interactable = cost >= 0;
    }

    private static string RarityLabel(Item item)
    {
        string name = Gift.RarityName(ForgeManager.RarityKey(item.rarity), false) ?? item.rarity.ToString();
        return char.ToUpper(name[0]) + name.Substring(1);
    }

    // ---- the confirmation and the strikes of the forge

    private void BuildOverlay(Transform root)
    {
        Text model = UIBuilder.ModelText;
        overlay = UIBuilder.Child("Confirm", root, Vector2.zero, Vector2.one);
        // dark, and it takes every click made outside of its box
        UIBuilder.Image(overlay, null, shadeColor, true);

        RectTransform box = UIBuilder.Child("Box", overlay, new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.72f));
        Image frame = UIBuilder.Image(box, UIBuilder.ModelPanel.sprite, Color.white, true);
        frame.type = UIBuilder.ModelPanel.type;

        overlayTitle = UIBuilder.Text(UIBuilder.Child("Title", box, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.96f)),
            model, "", 52, TextAnchor.MiddleCenter);

        // the item on the fire of the forge
        RectTransform fire = UIBuilder.Child("Fire", box, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(300f, 300f));
        overlayGlow = UIBuilder.Image(fire, FxSprites.Soft, fireColor, false);
        overlayIconRect = UIBuilder.Child("Icon", box, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(170f, 170f));
        overlayIcon = UIBuilder.Image(overlayIconRect, null, Color.white, false);
        overlayIcon.preserveAspect = true;

        overlayText = UIBuilder.Text(UIBuilder.Child("Text", box, new Vector2(0.06f, 0.2f), new Vector2(0.94f, 0.4f)),
            model, "", 36, TextAnchor.MiddleCenter);

        RectTransform buttons = UIBuilder.Child("Buttons", box, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.18f));
        confirmButtons = buttons.gameObject;
        UIBuilder.Button(UIBuilder.Child("Yes", buttons, new Vector2(0f, 0f), new Vector2(0.47f, 1f)), "Forger", 40, Confirm);
        UIBuilder.Button(UIBuilder.Child("No", buttons, new Vector2(0.53f, 0f), new Vector2(1f, 1f)), "Annuler", 40, HideOverlay);

        overlay.gameObject.SetActive(false);
    }

    private void AskConfirmation(Item item)
    {
        if (striking || ForgeManager.Instance.isBusy) return;
        int cost = ForgeManager.Instance.CostOf(item);
        if (cost < 0) return;
        if (Inventory.Instance.CurrentMoney < cost)
        {
            MessagePanel.instance.DisplayMessage("Pas assez d'or",
                "La forge demande " + UIBuilder.Number(cost) + " pièces pour cet objet, vous n'en avez que "
                + UIBuilder.Number(Inventory.Instance.CurrentMoney) + ".\n"
                + "Partez en expédition et vendez votre butin pour remplir vos coffres !");
            return;
        }
        chosen = item;
        overlayTitle.text = item.GetColoredName();
        overlayIcon.sprite = item.graphics;
        overlayIconRect.localScale = Vector3.one;
        overlayIconRect.localRotation = Quaternion.identity;
        overlayGlow.color = fireColor;
        overlayText.text = "Forger cet objet pour <b>" + UIBuilder.Number(cost) + " pièces</b> ?\n"
            + "Il deviendra un équipement " + RarityLabel(item).ToLowerInvariant()
            + " de la forme de son icône, aux caractéristiques tirées au hasard.";
        confirmButtons.SetActive(true);
        overlay.gameObject.SetActive(true);
        overlay.SetAsLastSibling();
        SoundManager.Play(Sfx.PanelOpen);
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
        chosen = null;
        if (overlay != null) overlay.gameObject.SetActive(false);
    }

    private void Confirm()
    {
        if (chosen == null || striking || ForgeManager.Instance.isBusy) return;
        StartCoroutine(Strike(chosen));
    }

    /// <summary>
    /// The forge strikes the item while the server answers, for a moment at least; then the fire flares up and the
    /// equipment is shown.
    /// </summary>
    private IEnumerator Strike(Item item)
    {
        striking = true;
        confirmButtons.SetActive(false);
        overlayText.text = "La forge chauffe...";

        bool answered = false;
        Item made = null;
        ForgeManager.Instance.Forge(item, result =>
        {
            answered = true;
            made = result;
        });

        float start = Time.unscaledTime;
        int strike = 0;
        while (!answered || Time.unscaledTime - start < minStrikeDuration)
        {
            // a strike: the item jumps, the fire flares up, the hammer rings a little higher each time
            SoundManager.Play(Sfx.Hit, 0.8f + 0.08f * Mathf.Min(strike, 8));
            strike++;
            float strikeStart = Time.unscaledTime;
            while (Time.unscaledTime - strikeStart < strikePeriod)
            {
                float t = (Time.unscaledTime - strikeStart) / strikePeriod;
                float punch = 1f - t;
                overlayIconRect.localScale = Vector3.one * (1f + 0.25f * punch * punch);
                overlayIconRect.localRotation = Quaternion.Euler(0f, 0f, (strike % 2 == 0 ? 8f : -8f) * punch);
                overlayGlow.rectTransform.localScale = Vector3.one * (1f + 0.35f * punch);
                yield return null;
            }
        }
        overlayIconRect.localScale = Vector3.one;
        overlayIconRect.localRotation = Quaternion.identity;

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
        LootPanel.instance.ShowItems("Forge réussie !", new List<Item> { made });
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
}
