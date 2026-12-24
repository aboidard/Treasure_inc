using UnityEngine;
using UnityEngine.UI;
using System.Linq;
using System;

public partial class SendExpeditionPanel : Panel
{
    public Location location;
    public Text locationText;
    /// <summary>The difficulty of the location (its level) as stars, made under locationText.</summary>
    private RectTransform difficultyStars;
    public Image locationImage;
    public Text costText;
    /// <summary>How many floors an expedition of the story goes down: always the most.</summary>
    public const int Floors = 10;
    public int floor = Floors;
    public Slider floorSlider;
    public Text floorText;
    public GameObject locationGridPanel;
    public GameObject locationGridButtonPrefab;
    public LocationGridButton locationButtonSelected;
    public bool isDiging;
    public static SendExpeditionPanel instance;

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
        UpdateUI();
    }

    public void UpdateUI()
    {
        // the expeditions of the story always go down every floor: there is no length to choose any more
        floor = Floors;
        if (floorSlider != null) floorSlider.gameObject.SetActive(false);
        if (floorText != null) floorText.gameObject.SetActive(false);

        locationText.text = location.name;
        locationImage.sprite = location.graphics;
        if (difficultyStars == null) difficultyStars = CreateDifficultyStars();
        DifficultyStars.Show(difficultyStars, location.level);
        ShowCost();
    }

    /// <summary>The cost of all the cases chosen; that of one expedition while there is none.</summary>
    private void ShowCost()
    {
        int cost = ExpeditionManager.instance.ComputeCost(floor, location) * Math.Max(1, selection.Count);
        costText.text = cost == 0 ? L.T("expedition.free") : "- " + cost;
    }

    /// <summary>The difficulty of the location as stars, under its name.</summary>
    private RectTransform CreateDifficultyStars()
    {
        // the row laid out in the scene; built by code under the name when the scene has not got it
        RectTransform placed = locationText.transform.parent.Find("DifficultyStars") as RectTransform;
        if (placed != null) return placed;
        RectTransform nameRect = locationText.rectTransform;
        float width = nameRect.anchorMax.x - nameRect.anchorMin.x;
        float height = nameRect.anchorMax.y - nameRect.anchorMin.y;
        // slightly raised, so that they sit right under the text of the name rather than under its box
        float raise = height * 1.5f;
        RectTransform stars = DifficultyStars.Create(locationText.transform.parent,
            new Vector2(nameRect.anchorMin.x + width * 0.3f, nameRect.anchorMin.y - height * 0.5f + raise),
            new Vector2(nameRect.anchorMax.x - width * 0.3f, nameRect.anchorMin.y + raise), location.level);
        return stars;
    }

    /// <summary>
    /// The button of the menu: it first asks where to go, the story (the locations of this panel), the mine or the events,
    /// in a small menu above the button (like the one of the crew).
    /// </summary>
    public void OpenExpeditionMenu()
    {
        if (IsOpen())
        {
            Show();
            return;
        }
        RectTransform anchor = FindMenuButton();
        if (anchor == null)
        {
            Show();
            return;
        }
        ExpeditionMenu.Toggle(anchor, Show, () => Match3Panel.instance.Choose(), EventsWindow.Show);
    }

    /// <summary>The button of the main menu bound to OpenExpeditionMenu in the scene: the menu opens above it.</summary>
    private RectTransform FindMenuButton()
    {
        foreach (Button button in FindObjectsOfType<Button>(true))
        {
            Button.ButtonClickedEvent click = button.onClick;
            for (int i = 0; i < click.GetPersistentEventCount(); i++)
            {
                if (click.GetPersistentTarget(i) == this && click.GetPersistentMethodName(i) == "OpenExpeditionMenu")
                {
                    return button.GetComponent<RectTransform>();
                }
            }
        }
        return null;
    }

    /// <summary>The send button of the panel (bound to OnClickSend in the scene); null if the scene has none.</summary>
    public RectTransform SendButton
    {
        get
        {
            if (sendButton == null)
            {
                foreach (Button button in panel.GetComponentsInChildren<Button>(true))
                {
                    Button.ButtonClickedEvent click = button.onClick;
                    for (int i = 0; i < click.GetPersistentEventCount(); i++)
                    {
                        if (click.GetPersistentTarget(i) == this && click.GetPersistentMethodName(i) == "OnClickSend")
                        {
                            sendButton = button.GetComponent<RectTransform>();
                        }
                    }
                }
            }
            return sendButton;
        }
    }
    private RectTransform sendButton;

    /// <summary>Shows the first location of level 1, where the server sends the expedition of the tutorial.</summary>
    public void ShowTutorialLocation()
    {
        Location first = LocationsDatabase.instance.allLocations.Where(l => l.level <= 1).OrderBy(l => l.id).FirstOrDefault();
        if (first == null || first == location) return;
        location = first;
        CreateGridLocation();
        UpdateUI();
    }

    public void OnClickNextLocation()
    {
        if (isDiging) return;

        int NextLocationId = location.id + 1;
        if (NextLocationId > LocationsDatabase.instance.allLocations.Count())
        {
            NextLocationId = 1;
        }
        location = LocationsDatabase.instance.allLocations.Single(x => x.id == NextLocationId);

        CreateGridLocation();
        UpdateUI();
    }
    public void OnClickPreviousLocation()
    {
        if (isDiging) return;

        int previousLocationId = location.id - 1;
        if (previousLocationId == 0)
        {
            previousLocationId = LocationsDatabase.instance.allLocations.Count();
        }
        location = LocationsDatabase.instance.allLocations.Single(x => x.id == previousLocationId);

        CreateGridLocation();
        UpdateUI();
    }

    public void OnValueChangedSlider()
    {
        int value = (int)Math.Round(floorSlider.value);
        // one tick per floor, higher as the expedition goes deeper
        if (value != floor) SoundManager.Play(Sfx.Tick, 0.8f + 0.04f * value);
        floor = value;
        UpdateUI();
    }

    /// <summary>
    /// An expedition needs a character to lead it: false, with a message, while they are all on an expedition.
    /// Nothing can then be dug or sent until the chest of one of their expeditions is opened.
    /// </summary>
    public bool CheckCharacterAvailable()
    {
        if (CharacterManager.Instance.AnyAvailable()) return true;

        MessagePanel.instance.DisplayMessage(L.T("error.nobody.title"), L.T("error.nobody"));
        return false;
    }

    public void OnClickSend()
    {
        if (isDiging || ExpeditionManager.instance.isSending) return;
        if (!CheckCharacterAvailable()) return;
        // every place of the grid of the expeditions is taken: nothing leaves until one comes back
        if (!ExpeditionManager.instance.CheckRoom(ExpeditionGridPanel.SIZE_S)) return;

        if (!CharacterManager.Instance.loaded)
        {
            // the characters could not be read when the game started: try again before asking who leaves
            CharacterManager.Instance.Refresh(ok =>
            {
                if (ok) OnClickSend();
                else MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("error.characters"));
            });
            return;
        }

        if (TutorialManager.SendsExpedition)
        {
            // the expedition of the tutorial: Kentucky Johanes leaves, where and as the server says
            CharacterChooser.Show(panel.transform, locationText, panel.GetComponent<Image>().sprite, character =>
            {
                if (isDiging || ExpeditionManager.instance.isSending) return;
                if (!ExpeditionManager.instance.CheckRoom(ExpeditionGridPanel.SIZE_S)) return;
                ExpeditionManager.instance.SendTutorialExpedition(character, location, () =>
                {
                    DestroyGridLocation();
                    Close();
                });
            }, character => character.num == TutorialManager.KENTUCKY);
            return;
        }

        if (Locked)
        {
            MessagePanel.instance.DisplayMessage(L.T("story.locked.title"), LockedText());
            return;
        }

        // an expedition of the story explores a case of the map, revealed and that no expedition explores
        KeepSendable();
        if (selection.Count == 0)
        {
            MessagePanel.instance.DisplayMessage(L.T("story.choose.title"), L.T("story.choose"));
            return;
        }
        if (selection.Count > 1)
        {
            SendSelection();
            return;
        }
        LocationGridButton chosen = selection[0];

        // the user chooses who leads the expedition, then it is sent
        CharacterChooser.Show(panel.transform, locationText, panel.GetComponent<Image>().sprite, character =>
        {
            if (isDiging || ExpeditionManager.instance.isSending) return;
            // an expedition may have left meanwhile
            if (!ExpeditionManager.instance.CheckRoom(ExpeditionGridPanel.SIZE_S)) return;

            int caseId = chosen.caseId;
            int? given = ChosenTreasureMap != null ? ChosenTreasureMap.id : (int?)null;
            ExpeditionManager.instance.SendExpedition(location, floor, caseId, character, () =>
            {
                //MessagePanel.instance.DisplayMessage("Equipe envoyée !", "l'éxpédition \"" + expedition.name + "\" à été envoyée en " + location.name + " pour une durée de " + time + " mois !");
                DestroyGridLocation();
                Close();
            }, given);
        });
    }

    private void DestroyGridLocation()
    {
        // a dig under way stops with its button
        isDiging = false;
        scouting++;
        selection.Clear();
        locationButtonSelected = null;
        caseTouched = null;
        // only the cases: the white map and the buttons above it stay
        foreach (LocationGridButton button in locationGridPanel.GetComponentsInChildren<LocationGridButton>(true))
        {
            button.transform.SetParent(null, false);
            Destroy(button.gameObject);
        }
    }

    /// <summary>The cases of the map of the location, under the fog until the map is read, then the map.</summary>
    public void CreateGridLocation()
    {
        map = null;
        BuildCases();
        LoadMap();
    }

    private void BuildCases()
    {
        DestroyGridLocation();
        for (var i = 0; i < CaseCount; i++)
        {
            GameObject button = Instantiate(locationGridButtonPrefab, locationGridPanel.transform);
            LocationGridButton buttonScript = button.GetComponent<LocationGridButton>();
            buttonScript.caseId = i;

            button.GetComponent<Button>().onClick.AddListener(delegate { buttonScript.ClickLocation(); });
        }
        HideLocationButtons();
        LayoutCases();
        ShowLocked();
        RefreshControls();
    }

    public void HideLocationButtons()
    {
        // the cases only: the drawing of the map and the buttons above it must stay visible
        foreach (LocationGridButton button in locationGridPanel.GetComponentsInChildren<LocationGridButton>(true))
        {
            var image = button.GetComponent<Image>();
            var tempColor = image.color;
            tempColor.a = 0f;
            image.color = tempColor;
        }
    }

    protected override void WillShow()
    {
        if (scoutButton == null)
        {
            BuildStoryLayout();
            RefreshControls();
        }
        CreateGridLocation();
        UIManager.instance.setCameraPosition(CameraMovement.POSITION_SEND);
    }
}
