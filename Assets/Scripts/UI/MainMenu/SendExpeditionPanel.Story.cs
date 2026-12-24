using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The map of the story in the panel that sends the expeditions: a grid of cases under a fog of war (getMap), over
/// the drawing of the region. A case is chosen by touching it; the scout button above the map, at its top right,
/// tells its rarity, and the treasure map button next to it gives one of the maps of the inventory to the
/// expedition. The strip under the map tells what is left of the chosen case.
/// The drawing, the buttons, the strip and the "SOON" veil live in the scene, under LocationGridPanel, where they are
/// laid out in the editor: the code only finds and
/// fills them, without moving them. When the scene does not have them, they are built by code.
/// </summary>
public partial class SendExpeditionPanel
{
    /// <summary>The map of the location, as the engine last told it; null until it is read.</summary>
    public StoryMapAPI map;
    private int columns = 6;
    private int rows = 4;
    private RectTransform backdrop;
    private RectTransform soon;
    // the strip under the map that tells what is left of the chosen case
    private RectTransform caseInfo;
    private RectTransform veinFill;
    private Image veinColor;
    private Text veinPercent;
    private Text caseDetails;
    private Text casePrompt;
    // under the name of the location: how many of its cases are finished (green check)
    private RectTransform progress;
    /// <summary>How many lines of story.rarity.unknown.N there are, for a case no scout went to.</summary>
    private const int UnknownLines = 8;
    // the line drawn when the case was chosen, and the case it was drawn for
    private int unknownLine;
    private LocationGridButton unknownLineCase;
    private const int VeinFloor = LocationGridButton.VeinFloor;

    /// <summary>
    /// Whether the location shown is still locked, as its map tells: the server unlocks a region once enough cases of
    /// the one before are completed (20). Its map shows under the veil, and nothing can be scouted nor sent there.
    /// </summary>
    public bool Locked => map != null && !map.unlocked;

    /// <summary>What unlocks the location shown: "Complete 20 cases in Mordak (12/20)".</summary>
    public string LockedText()
    {
        if (map == null || string.IsNullOrEmpty(map.unlockAfter)) return L.T("story.locked.short");
        return L.F("story.locked", map.unlockCompleted, RegionName(map.unlockAfter),
            Mathf.Min(map.unlockProgress, map.unlockCompleted));
    }

    /// <summary>The name of the location of a region (one region per location), as the game shows it.</summary>
    private static string RegionName(string region)
    {
        Location found = LocationsDatabase.instance != null
            ? LocationsDatabase.instance.allLocations.FirstOrDefault(l => l.name.ToLowerInvariant() == region) : null;
        return found != null ? found.name : char.ToUpper(region[0]) + region.Substring(1);
    }
    private string backdropRegion;
    private Button scoutButton;
    private Button mapButton;
    private Image mapIcon;
    private Text mapLabel;
    /// <summary>The treasure map given to the next expedition; null: none.</summary>
    private Item treasureMap;
    private int mapRequest;

    /// <summary>Whether a scout was sent since the panel opened, whatever he found (for the tutorial).</summary>
    public bool ScoutTried { get; private set; }

    public int Village => map != null ? map.village : 8;
    public int CaseCount => columns * rows;
    public Item ChosenTreasureMap => treasureMap;
    public RectTransform ScoutButton => scoutButton != null ? scoutButton.GetComponent<RectTransform>() : null;
    public RectTransform VillageButton
    {
        get
        {
            LocationGridButton village = CaseButton(Village);
            return village != null ? village.GetComponent<RectTransform>() : null;
        }
    }

    public LocationGridButton CaseButton(int id)
    {
        return Cases().FirstOrDefault(b => b.caseId == id);
    }

    private IEnumerable<LocationGridButton> Cases()
    {
        return locationGridPanel.GetComponentsInChildren<LocationGridButton>(true);
    }

    /// <summary>The cases take their place on the grid of the map, row after row from the top left.</summary>
    private void LayoutCases()
    {
        foreach (LayoutGroup group in locationGridPanel.GetComponents<LayoutGroup>()) group.enabled = false;
        ContentSizeFitter fitter = locationGridPanel.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
        UpdateBackdrop();
        foreach (LocationGridButton button in Cases())
        {
            RectTransform rect = button.GetComponent<RectTransform>();
            int column = button.caseId % columns;
            int row = button.caseId / columns;
            rect.anchorMin = new Vector2((float)column / columns, 1f - (float)(row + 1) / rows);
            rect.anchorMax = new Vector2((float)(column + 1) / columns, 1f - (float)row / rows);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(1f, 1f);
            rect.offsetMax = new Vector2(-1f, -1f);
            button.ShowCase(map != null ? map.Case(button.caseId) : null, button.caseId == Village);
        }
    }

    // ---- what the map is made of: in the scene, or built by code when the scene has not got it

    /// <summary>
    /// Finds under LocationGridPanel what the map is made of (StoryMap, Soon, CaseInfo, ScoutButton,
    /// TreasureMapButton), builds what is missing, then binds it. Also run in the editor by the menu that adds them to
    /// the scene.
    /// </summary>
    public void BuildStoryLayout()
    {
        Transform grid = locationGridPanel.transform;
        backdrop = Found(grid, "StoryMap") ?? CreateBackdrop();
        soon = Found(grid, "Soon") ?? CreateSoon();
        caseInfo = Found(grid, "CaseInfo") ?? CreateCaseInfo();
        RectTransform scout = Found(grid, "ScoutButton") ?? CreateScoutButton();
        RectTransform treasure = Found(grid, "TreasureMapButton") ?? CreateTreasureMapButton();

        progress = Found(panel.transform, "LocationProgress") ?? CreateProgress();

        Text soonText = Part<Text>(soon, "Text");
        if (soonText != null) soonText.text = Say("story.locked.label");

        Text label = Part<Text>(caseInfo, "Label");
        if (label != null) label.text = Say("story.vein");
        veinFill = Part<RectTransform>(caseInfo, "Bar/Fill");
        veinColor = Part<Image>(caseInfo, "Bar/Fill");
        veinPercent = Part<Text>(caseInfo, "Percent");
        caseDetails = Part<Text>(caseInfo, "Details");
        casePrompt = Part<Text>(caseInfo, "Prompt");
        if (casePrompt != null) casePrompt.text = Say("story.choose.case");

        scoutButton = scout.GetComponent<Button>();
        int cost = locationGridButtonPrefab.GetComponent<LocationGridButton>().digCost;
        Text scoutText = Part<Text>(scout, "Text");
        if (scoutText != null) scoutText.text = Say("story.scout") + (cost > 0 ? "  - " + UIBuilder.Number(cost) : "");
        Image pickaxe = Part<Image>(scout, "Pickaxe");
        if (pickaxe != null && pickaxe.sprite == null) pickaxe.sprite = PickaxeSprite();

        mapButton = treasure.GetComponent<Button>();
        mapLabel = Part<Text>(treasure, "Text");
        mapIcon = Part<Image>(treasure, "Map");
        if (Application.isPlaying)
        {
            // the scene holds no listener: they are bound here
            scoutButton.onClick.RemoveAllListeners();
            scoutButton.onClick.AddListener(OnClickScout);
            mapButton.onClick.RemoveAllListeners();
            mapButton.onClick.AddListener(OnClickTreasureMap);
        }
    }

    private static RectTransform Found(Transform parent, string name) => parent.Find(name) as RectTransform;

    private static T Part<T>(Transform root, string path) where T : Component
    {
        Transform part = root.Find(path);
        return part != null ? part.GetComponent<T>() : null;
    }

    /// <summary>A text of strings.csv; its key in the editor when the texts are not loaded.</summary>
    private static string Say(string key)
    {
        try
        {
            return L.T(key);
        }
        catch (Exception)
        {
            return key;
        }
    }

    /// <summary>The drawing of the region under the cases, filling the grid.</summary>
    private RectTransform CreateBackdrop()
    {
        RectTransform rect = UIBuilder.Child("StoryMap", locationGridPanel.transform, Vector2.zero, Vector2.one);
        rect.SetAsFirstSibling();
        string region = location != null ? location.name.ToLowerInvariant() : "mordak";
        Sprite art = StoryMapStyle.Background(region);
        UIBuilder.Image(rect, art, art != null ? Color.white : StoryMapStyle.Grid, false);
        rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return rect;
    }

    /// <summary>
    /// The drawing of the region when there is one, otherwise a white cell for each case with a thin grey line
    /// between them. The rectangle of the drawing is that of the scene: only its picture and its cells change.
    /// </summary>
    private void UpdateBackdrop()
    {
        // each location has a map of its own, named after it (mordak, gardakan, ondrakar)
        string region = map != null && !string.IsNullOrEmpty(map.region) ? map.region : location.name.ToLowerInvariant();
        if (backdrop == null) BuildStoryLayout();
        if (backdrop.childCount == CaseCount && backdropRegion == region) return;
        backdropRegion = region;
        Sprite art = StoryMapStyle.Background(region);
        Image image = backdrop.GetComponent<Image>();
        if (image == null) image = UIBuilder.Image(backdrop, null, Color.white, false);
        image.sprite = art;
        image.color = art != null ? Color.white : StoryMapStyle.Grid;
        foreach (Transform cell in backdrop.Cast<Transform>().ToList()) Destroy(cell.gameObject);
        backdrop.DetachChildren();
        for (int id = 0; id < CaseCount; id++)
        {
            int column = id % columns;
            int row = id / columns;
            RectTransform cell = UIBuilder.Child("Cell" + id, backdrop,
                new Vector2((float)column / columns, 1f - (float)(row + 1) / rows),
                new Vector2((float)(column + 1) / columns, 1f - (float)row / rows));
            cell.offsetMin = new Vector2(1f, 1f);
            cell.offsetMax = new Vector2(-1f, -1f);
            UIBuilder.Image(cell, null, art != null ? StoryMapStyle.Clear : StoryMapStyle.Paper, false);
        }
    }

    /// <summary>Reads the map of the location again, then shows it.</summary>
    public void LoadMap()
    {
        // on the network manager, which is always active: this panel may be hidden meanwhile
        NetworkManager.Instance.StartCoroutine(GetMap());
    }

    private IEnumerator GetMap()
    {
        int request = ++mapRequest;
        Location asked = location;
        long status = 0;
        string response = null;
        string endPoint = String.Format(NetworkManager.storyMapEndPoint, "{0}", Uri.EscapeDataString(asked.name));
        yield return NetworkManager.Instance.GetJson(endPoint, (code, text) =>
        {
            status = code;
            response = text;
        });
        // the location changed meanwhile, or the map was asked again
        if (request != mapRequest || asked != location) yield break;
        if (status != 200)
        {
            Debug.LogWarning("the map of " + asked.name + " could not be read: " + status + " " + response);
            if (IsShown) MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("story.error.map"));
            yield break;
        }

        map = JsonConvert.DeserializeObject<StoryMapAPI>(response);
        if (map.columns > 0 && map.rows > 0 && (map.columns != columns || map.rows != rows))
        {
            columns = map.columns;
            rows = map.rows;
            BuildCases();
        }
        ShowMap();
    }

    private void ShowMap()
    {
        LayoutCases();
        LocationGridButton selected = locationButtonSelected;
        if (selected != null && !selected.CanBeSent) selected.Unselect();
        ShowLocked();
        RefreshControls();
    }

    /// <summary>
    /// The veil over the map of a locked location (the object "Soon" of the scene), with what unlocks it; it takes the
    /// touches of its cases.
    /// </summary>
    private void ShowLocked()
    {
        if (soon == null) BuildStoryLayout();
        soon.gameObject.SetActive(Locked);
        Text info = Part<Text>(soon, "Info");
        if (info != null) info.text = LockedText();
        // above the cases, under the buttons of the map
        soon.SetAsLastSibling();
        if (scoutButton != null) scoutButton.transform.SetAsLastSibling();
        if (mapButton != null) mapButton.transform.SetAsLastSibling();
    }

    /// <summary>
    /// The strip under the map: for the chosen case, the vein left (a bar that empties at each pass, down to its
    /// floor), the rarity the scout found and whether it is being explored.
    /// </summary>
    private RectTransform CreateSoon()
    {
        RectTransform rect = UIBuilder.Child("Soon", locationGridPanel.transform, Vector2.zero, Vector2.one);
        rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        UIBuilder.Image(rect, null, new Color(0.05f, 0.05f, 0.1f, 0.72f), true);
        Text big = UIBuilder.Text(UIBuilder.Child("Text", rect, new Vector2(0.05f, 0.3f), new Vector2(0.95f, 0.85f)),
            UIBuilder.ModelText, "", 120, TextAnchor.MiddleCenter);
        big.color = new Color(1f, 0.85f, 0.3f, 1f);
        Text small = UIBuilder.Text(UIBuilder.Child("Info", rect, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.3f)),
            UIBuilder.ModelText, "", 36, TextAnchor.MiddleCenter);
        small.color = Color.white;
        rect.gameObject.SetActive(false);
        return rect;
    }

    private RectTransform CreateCaseInfo()
    {
        const float height = 76f;
        RectTransform caseInfo;
        caseInfo = UIBuilder.Child("CaseInfo", locationGridPanel.transform, Vector2.zero, new Vector2(1f, 0f));
        caseInfo.pivot = new Vector2(0.5f, 1f);
        caseInfo.offsetMin = new Vector2(0f, -6f - height);
        caseInfo.offsetMax = new Vector2(0f, -6f);
        caseInfo.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        UIBuilder.Image(caseInfo, null, new Color(0f, 0f, 0f, 0.45f), false);

        Text label = UIBuilder.Text(UIBuilder.Child("Label", caseInfo, new Vector2(0.02f, 0.52f), new Vector2(0.3f, 0.98f)),
            UIBuilder.ModelText, "", 26, TextAnchor.MiddleLeft);
        label.color = Color.white;
        RectTransform bar = UIBuilder.Child("Bar", caseInfo, new Vector2(0.31f, 0.6f), new Vector2(0.97f, 0.9f));
        UIBuilder.Image(bar, null, new Color(0.15f, 0.12f, 0.1f, 1f), false);
        RectTransform fill = UIBuilder.Child("Fill", bar, Vector2.zero, Vector2.one);
        UIBuilder.Image(fill, null, new Color(1f, 0.82f, 0.2f), false);
        Text details = UIBuilder.Text(UIBuilder.Child("Details", caseInfo, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.5f)),
            UIBuilder.ModelText, "", 24, TextAnchor.MiddleLeft);
        details.color = Color.white;
        Text prompt = UIBuilder.Text(UIBuilder.Child("Prompt", caseInfo, new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.96f)),
            UIBuilder.ModelText, "", 28, TextAnchor.MiddleCenter);
        prompt.color = Color.white;
        return caseInfo;
    }

    private RectTransform CreateProgress()
    {
        RectTransform rect = UIBuilder.Child("LocationProgress", panel.transform, new Vector2(0.5f, 0f),
            new Vector2(0f, 994f), new Vector2(600f, 36f));
        UIBuilder.Image(rect, null, new Color(0.15f, 0.12f, 0.1f, 1f), false);
        RectTransform fill = UIBuilder.Child("Fill", rect, Vector2.zero, new Vector2(0f, 1f));
        UIBuilder.Image(fill, null, new Color(1f, 0.82f, 0.2f), false);
        Text count = UIBuilder.Text(UIBuilder.Child("Text", rect, Vector2.zero, Vector2.one),
            UIBuilder.ModelText, "", 28, TextAnchor.MiddleCenter);
        count.color = Color.white;
        return rect;
    }

    /// <summary>
    /// The share of the cases of the location that are finished, those with the green check. Not what unlocks the next
    /// location: the server counts the cases done to their end at least once (unlockProgress).
    /// </summary>
    private void ShowProgress()
    {
        if (progress == null) return;
        progress.gameObject.SetActive(!Locked);
        int done = map != null && map.cases != null ? map.cases.Count(c => c.IsFinished) : 0;
        RectTransform fill = Part<RectTransform>(progress, "Fill");
        if (fill != null) fill.anchorMax = new Vector2(Mathf.Clamp01((float)done / CaseCount), 1f);
        Text count = Part<Text>(progress, "Text");
        if (count != null) count.text = done + " / " + CaseCount;
    }

    private void ShowCaseInfo(LocationGridButton selected)
    {
        if (caseInfo == null) BuildStoryLayout();
        caseInfo.gameObject.SetActive(!Locked);
        if (casePrompt == null || veinFill == null || caseDetails == null) return;
        StoryCaseAPI state = selected != null ? selected.State : null;
        bool chosen = state != null && state.revealed;
        casePrompt.gameObject.SetActive(!chosen);
        foreach (Transform child in caseInfo)
        {
            if (child != casePrompt.transform) child.gameObject.SetActive(chosen);
        }
        if (!chosen) return;

        // the bar fills as the case is worked, full when it gives no less any more (its floor)
        int percent = Mathf.Clamp(state.lootPercent, 0, 100);
        float t = Mathf.InverseLerp(100f, VeinFloor, percent);
        veinFill.anchorMax = new Vector2(t, 1f);
        // the bar and its percent of before, if the scene still has them
        if (veinPercent != null) veinPercent.gameObject.SetActive(false);
        Transform floor = caseInfo.Find("Bar/Floor");
        if (floor != null) floor.gameObject.SetActive(false);
        // gold at first, ochre then red as the vein runs out
        Color gold = new Color(1f, 0.82f, 0.2f), ochre = new Color(0.8f, 0.5f, 0.15f), red = new Color(0.75f, 0.2f, 0.12f);
        if (veinColor != null) veinColor.color = t < 0.5f ? Color.Lerp(gold, ochre, t * 2f) : Color.Lerp(ochre, red, (t - 0.5f) * 2f);

        string details = "";
        if (state.rarity.HasValue)
        {
            Color color = state.rarity.Value > 0
                ? LocationGridButton.RarityColor((EventLocationType)state.rarity.Value, Color.white) : Color.white;
            details += ScoutSays(state.rarity.Value, color);
        }
        else
        {
            details += UnknownLine(selected);
        }
        if (state.exploring) details += "   " + L.T("story.exploring");
        caseDetails.text = details;
    }

    /// <summary>
    /// One of the lines for a case no scout went to yet, drawn at random each time a case is chosen (not when the
    /// panel is refreshed), never the same twice in a row.
    /// </summary>
    private string UnknownLine(LocationGridButton selected)
    {
        if (selected != unknownLineCase || unknownLine == 0)
        {
            int line = UnityEngine.Random.Range(1, UnknownLines);
            // the last line is left out of the draw: the numbers from it on move up by one
            if (unknownLine > 0 && line >= unknownLine) line++;
            else if (unknownLine == 0) line = UnityEngine.Random.Range(1, UnknownLines + 1);
            unknownLine = line;
            unknownLineCase = selected;
        }
        return L.T("story.rarity.unknown." + unknownLine);
    }

    /// <summary>
    /// What the scout found, told as how much there is to bring back (story.scout.loot.N): from "nothing but pebbles"
    /// (nothing found) through a purse (0: common) up to a mountain of gold (4: legendary). The words between <c> and
    /// </c> take the color of the rarity.
    /// </summary>
    private static string ScoutSays(int rarity, Color color)
    {
        int line = rarity < 0 ? 0 : Mathf.Min(rarity, 4) + 1;
        return L.T("story.scout.loot." + line)
            .Replace("<c>", "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">").Replace("</c>", "</color>");
    }

    /// <summary>The scout and treasure map buttons, above the top right corner of the map, as built by code.</summary>
    private Vector2 ControlSize()
    {
        Canvas.ForceUpdateCanvases();
        Rect grid = locationGridPanel.GetComponent<RectTransform>().rect;
        float height = grid.height > 0 ? Mathf.Clamp(grid.height / rows * 0.7f, 36f, 70f) : 50f;
        float width = grid.width > 0 ? Mathf.Clamp(grid.width * 0.42f, 160f, 320f) : 220f;
        return new Vector2(width, height);
    }

    private RectTransform CreateScoutButton()
    {
        Vector2 size = ControlSize();
        RectTransform scout = Control("ScoutButton", new Vector2(0f, 6f), size);
        UIBuilder.Button(scout, "", 26, OnClickScout);
        Text scoutText = scout.GetComponentInChildren<Text>();
        scoutText.rectTransform.anchorMin = new Vector2(0.3f, 0.1f);
        Image icon = UIBuilder.Image(UIBuilder.Child("Pickaxe", scout, new Vector2(0.04f, 0.08f), new Vector2(0.26f, 0.92f)),
            PickaxeSprite(), Color.white, false);
        icon.preserveAspect = true;
        return scout;
    }

    private RectTransform CreateTreasureMapButton()
    {
        Vector2 size = ControlSize();
        RectTransform treasure = Control("TreasureMapButton", new Vector2(-(size.x + 8f), 6f), new Vector2(size.y * 2.2f, size.y));
        UIBuilder.Button(treasure, "", 24, OnClickTreasureMap);
        treasure.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(0.45f, 0.1f);
        // its picture follows the map chosen (RefreshControls)
        Image icon = UIBuilder.Image(UIBuilder.Child("Map", treasure, new Vector2(0.04f, 0.08f), new Vector2(0.42f, 0.92f)),
            null, Color.white, false);
        icon.preserveAspect = true;
        return treasure;
    }

    private RectTransform Control(string name, Vector2 position, Vector2 size)
    {
        RectTransform rect = UIBuilder.Child(name, locationGridPanel.transform, new Vector2(1f, 1f), Vector2.zero, size);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = position;
        rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return rect;
    }

    /// <summary>The icon of the dig of before, on its prefab: the scout uses it.</summary>
    public Sprite PickaxeSprite()
    {
        GameObject prefab = locationGridButtonPrefab.GetComponent<LocationGridButton>().pickaxePrefab;
        if (prefab == null) return null;
        // the prefab has a transparent background first: the pickaxe is the image that shows
        foreach (Image image in prefab.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite != null && image.color.a > 0f) return image.sprite;
        }
        SpriteRenderer sprite = prefab.GetComponentInChildren<SpriteRenderer>(true);
        return sprite != null ? sprite.sprite : null;
    }

    /// <summary>What the buttons above the map show: whether the chosen case can be scouted, the chosen map.</summary>
    public void RefreshControls()
    {
        if (scoutButton == null) return;
        LocationGridButton selected = locationButtonSelected;
        scoutButton.interactable = !Locked && selected != null && selected.CanBeSent && !selected.IsScouted;

        List<Item> maps = TreasureMap.InInventory();
        if (treasureMap != null && !maps.Any(m => m.id == treasureMap.id)) treasureMap = null;
        mapButton.gameObject.SetActive(maps.Count > 0 && !Locked);
        ShowCaseInfo(selected);
        ShowProgress();
        if (mapIcon == null || mapLabel == null) return;
        if (treasureMap == null)
        {
            mapIcon.sprite = TreasureMapArt.Sprites[0];
            mapIcon.color = new Color(1f, 1f, 1f, 0.35f);
            mapLabel.text = L.T("story.map.none") + " (" + maps.Count + ")";
        }
        else
        {
            int index = Array.IndexOf(TreasureMap.Rarities, treasureMap.rarity);
            mapIcon.sprite = TreasureMapArt.Sprites[Mathf.Max(0, index)];
            mapIcon.color = Color.white;
            int same = maps.Count(m => m.rarity == treasureMap.rarity);
            mapLabel.text = "<color=" + Item.getRarityColorString(treasureMap.rarity) + ">" + L.T("story.map.given")
                + "</color> (" + same + ")";
        }
    }

    /// <summary>A case was touched: the scout button tells whether it can be scouted.</summary>
    public void OnCaseSelected()
    {
        RefreshControls();
    }

    public void OnClickScout()
    {
        LocationGridButton selected = locationButtonSelected;
        if (selected == null)
        {
            MessagePanel.instance.DisplayMessage(L.T("story.choose.title"), L.T("story.choose"));
            return;
        }
        selected.Scout(found =>
        {
            ScoutTried = true;
            RefreshControls();
        });
    }

    /// <summary>The treasure map button: no map, then one of each rarity of the inventory, the least rare first.</summary>
    public void OnClickTreasureMap()
    {
        List<Item> maps = TreasureMap.InInventory();
        List<Item> choices = new List<Item> { null };
        foreach (Rarity rarity in TreasureMap.Rarities)
        {
            Item first = maps.FirstOrDefault(m => m.rarity == rarity);
            if (first != null) choices.Add(first);
        }
        int current = treasureMap == null ? 0 : choices.FindIndex(m => m != null && m.rarity == treasureMap.rarity);
        treasureMap = choices[(Math.Max(0, current) + 1) % choices.Count];
        RefreshControls();
    }

    /// <summary>The map given to the expedition was used (or is gone): it leaves the inventory.</summary>
    public void ForgetTreasureMap(int id)
    {
        if (Inventory.Instance != null && Inventory.Instance.Items != null) Inventory.Instance.Items.RemoveAll(i => i.id == id);
        if (treasureMap != null && treasureMap.id == id) treasureMap = null;
        RefreshControls();
    }
}
