using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tutorial of a new player, led by Marius, the founder of Treasure Inc. It starts when the main scene opens and
/// cannot be skipped: at each step only what Marius asks for can be touched (TutorialOverlay).
///   0 welcome     who Marius is and why the player runs the company
///   1 expedition  Kentucky Johanes leaves for 2 floors (the server always plans the same: a barricade, then a rat)
///   2 chest       the expedition is followed, the game pausing while Marius explains, then its chest is opened
///   3 equip       the machete of the chest goes to Kentucky
///   4 sell        the four trinkets of the chest are sold
///   5 summon      the money of the sale pays a summon
///   6 farewell    a character of the player's choice goes down the mine (Match3Panel), then Marius leaves the player to it
///   7 done
/// The server keeps the step reached (it sets 2 when the expedition leaves and 6 when the summon is made, the client
/// the others): a player who quits goes on from the step it reached. The numbers are those of the engine (Tutorial).
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public const int WELCOME = 0;
    public const int EXPEDITION = 1;
    public const int CHEST = 2;
    public const int EQUIP = 3;
    public const int SELL = 4;
    public const int SUMMON = 5;
    public const int FAREWELL = 6;
    public const int DONE = 7;

    /// <summary>The character of the expedition of the tutorial: Kentucky Johanes.</summary>
    public const int KENTUCKY = 1;

    /// <summary>
    /// The trinkets of the chest of the tutorial, those Marius has sold: their sprite and their price, as the engine
    /// gives them (Tutorial). Not their names, which are texts or keys depending on the version of the server.
    /// </summary>
    private static readonly (int graphics, int price)[] trinkets =
    {
        (46, 1500),  // the coins
        (48, 3200),  // the map
        (153, 1100), // the worm
        (142, 1200), // the scroll
    };

    private static TutorialManager instance;

    /// <summary>True as long as Marius leads the player, whatever the step.</summary>
    public static bool IsRunning => instance != null;

    /// <summary>True while the tutorial asks for its expedition: the send button leaves with Kentucky only.</summary>
    public static bool SendsExpedition => instance != null && instance.sendsExpedition;

    /// <summary>True while the tutorial asks for its summon: one draw, paid in gold (RecruitCost).</summary>
    public static bool SummonPending => instance != null && instance.summonPending;

    /// <summary>The price in gold of the summon of the tutorial, as the server says.</summary>
    public static int RecruitCost => instance != null ? instance.recruitCost : 0;

    /// <summary>True while the obstacle just met waits for Marius to explain it.</summary>
    public static bool HoldsEncounter => instance != null && instance.holdsEncounter;

    private TutorialOverlay overlay;
    private bool holdsEncounter;
    private bool expeditionAlreadyGone;
    private bool sendsExpedition;
    private bool summonPending;
    private bool summoned;
    private int recruitCost;
    /// <summary>The obstacles met by the expedition of the tutorial, in order.</summary>
    private readonly List<string> met = new List<string>();

    /// <summary>How many times the mine may fail to answer before Marius goes on without it: nobody stays stuck.</summary>
    private const int maxMineFailures = 2;
    private bool mineSettled;
    private int mineFailures;

    /// <summary>Starts the tutorial when the player has not finished it. Called once the main scene is open.</summary>
    public static void Begin()
    {
        if (instance != null) return;
        instance = new GameObject("TutorialManager").AddComponent<TutorialManager>();
    }

    private void Start()
    {
        ExpeditionRunPanel.EncounterMet += OnEncounter;
        StartCoroutine(Run());
    }

    private void OnDestroy()
    {
        ExpeditionRunPanel.EncounterMet -= OnEncounter;
        if (instance == this) instance = null;
        Time.timeScale = 1f;
    }

    /// <summary>The summon of the tutorial was made: Marius goes on once it is shown.</summary>
    public static void OnSummoned()
    {
        if (instance == null) return;
        instance.summoned = true;
        // from now on the portal shows its own price
        instance.summonPending = false;
    }

    /// <summary>The server had already sent the expedition (its answer was lost): the tutorial goes on to its chest.</summary>
    public static void OnExpeditionAlreadySent()
    {
        if (instance != null) instance.expeditionAlreadyGone = true;
    }

    /// <summary>A game of the mine is settled: what it brought back is on the screen (or the server lost it).</summary>
    public static void OnMineSettled()
    {
        if (instance != null) instance.mineSettled = true;
    }

    /// <summary>The server did not open the mine, or did not answer at its end.</summary>
    public static void OnMineFailed()
    {
        if (instance != null) instance.mineFailures++;
    }

    private void OnEncounter(ExpeditionRunPanel panel, EncounterAPI encounter)
    {
        if (panel.expedition == null || !panel.expedition.tutorial) return;
        met.Add(encounter.IsBarricade ? "barricade" : "monster");
        // the obstacle waits for Marius, who explains the two of them
        holdsEncounter = met.Count <= 2;
    }

    // ---- the scenario

    private IEnumerator Run()
    {
        // the look of the overlay comes from the scene
        while (InventoryPanel.instance == null) yield return null;
        overlay = TutorialOverlay.Create();

        // nothing can be touched until the step is known: Kentucky must not leave before the tutorial asks
        TutorialAPI state = null;
        while (state == null)
        {
            overlay.Wait();
            yield return NetworkManager.Instance.GetJson(NetworkManager.tutorialEndPoint, (status, text) =>
            {
                if (status == 200) state = JsonConvert.DeserializeObject<TutorialAPI>(text);
                else Debug.LogWarning("Tutorial not read (" + status + ") : " + text);
            });
            if (state == null) yield return Say(L.T("tuto.01"));
        }
        if (state.done)
        {
            Close();
            NewsWindow.OnTutorialOver();
            yield break;
        }
        recruitCost = state.recruitCost;
        while (!CharacterManager.Instance.loaded)
        {
            overlay.Wait();
            bool answered = false;
            CharacterManager.Instance.Refresh(ok => answered = true);
            while (!answered) yield return null;
            if (!CharacterManager.Instance.loaded) yield return Say(L.T("tuto.02"));
        }
        int step = state.step;

        if (step <= WELCOME)
        {
            yield return Welcome();
            yield return SetStep(EXPEDITION);
        }
        if (step <= EXPEDITION) yield return SendExpedition();
        if (step <= CHEST)
        {
            yield return FollowExpedition(step == CHEST || expeditionAlreadyGone);
            yield return SetStep(EQUIP);
        }
        if (step <= EQUIP)
        {
            yield return Equip();
            yield return SetStep(SELL);
        }
        if (step <= SELL)
        {
            yield return Sell();
            yield return SetStep(SUMMON);
        }
        if (step <= SUMMON) yield return Summon();
        yield return Mine();
        // before the farewell: a player who quits during it does not go down the mine again
        yield return SetStep(DONE);
        yield return Farewell();
        Close();
        NewsWindow.OnTutorialOver();
    }

    private void Close()
    {
        overlay.Hide();
        Destroy(overlay.gameObject);
        Destroy(gameObject);
    }

    private IEnumerator Welcome()
    {
        yield return Say(
            L.T("tuto.03"),
            L.T("tuto.04"),
            L.T("tuto.05"),
            L.T("tuto.06"),
            L.T("tuto.07"),
            L.T("tuto.08"),
            L.T("tuto.09"));
    }

    private IEnumerator SendExpedition()
    {
        sendsExpedition = true;
        SendExpeditionPanel send = SendExpeditionPanel.instance;
        yield return Do(() =>
        {
            if (ExpeditionMenu.IsOpen)
                return Guide(L.T("tuto.10"), ExpeditionMenu.StoryButton);
            return Guide(L.T("tuto.11"), ExpeditionButton());
        }, () => send.IsShown);

        send.ShowTutorialLocation();
        yield return Say(
            L.F("tuto.location", send.location.name),
            L.T("tuto.map.1"),
            L.T("tuto.map.2"));

        // the map of the story: a case is chosen, then a scout tells what it hides
        yield return Do(() =>
        {
            if (send.IsShown) return Guide(L.T("tuto.map.3"), send.VillageButton);
            if (ExpeditionMenu.IsOpen) return Guide(L.T("tuto.15"), ExpeditionMenu.StoryButton);
            return Guide(L.T("tuto.16"), ExpeditionButton());
        }, () => send.IsShown && send.locationButtonSelected != null && send.locationButtonSelected.caseId == send.Village);
        yield return Say(L.T("tuto.scout.1"));
        yield return Do(() =>
        {
            if (send.IsShown) return Guide(L.T("tuto.scout.2"), send.ScoutButton);
            if (ExpeditionMenu.IsOpen) return Guide(L.T("tuto.15"), ExpeditionMenu.StoryButton);
            return Guide(L.T("tuto.16"), ExpeditionButton());
        }, () => send.ScoutTried || (send.locationButtonSelected != null && send.locationButtonSelected.IsScouted));
        yield return Say(
            L.T("tuto.scout.3"),
            L.T("tuto.12"));

        yield return Do(() =>
        {
            if (CharacterChooser.IsOpen)
                return Guide(L.T("tuto.13"),
                    CharacterChooser.EntryOf(KENTUCKY));
            if (send.IsShown) return Guide(L.T("tuto.14"), send.SendButton);
            if (ExpeditionMenu.IsOpen) return Guide(L.T("tuto.15"), ExpeditionMenu.StoryButton);
            return Guide(L.T("tuto.16"), ExpeditionButton());
        }, () => TutorialExpedition() != null || expeditionAlreadyGone);
        sendsExpedition = false;
    }

    /// <summary>
    /// The expedition on its way, its obstacles explained, then its chest. resumed: the game was left meanwhile, the
    /// expedition is not on the screen any more (only its chest, once it is back).
    /// </summary>
    private IEnumerator FollowExpedition(bool resumed)
    {
        Expedition expedition = TutorialExpedition();
        if (expedition != null)
        {
            yield return Say(L.T("tuto.17"));
            yield return Do(() => Guide(L.T("tuto.18"), RunPanel(expedition)), () => met.Count >= 1);
            yield return Say(
                L.T("tuto.19"),
                L.T("tuto.20"));
            holdsEncounter = false;
            yield return Do(() => Guide(L.T("tuto.21"), RunPanel(expedition)), () => met.Count >= 2);
            yield return Say(
                L.T("tuto.22"),
                L.T("tuto.23"));
            holdsEncounter = false;
            yield return Do(() => Guide(L.T("tuto.24"), RunPanel(expedition)), () => ChestButton() != null);
        }
        else if (ChestButton() == null && CharacterManager.Instance.Get(KENTUCKY) != null
                 && CharacterManager.Instance.Get(KENTUCKY).IsAvailable)
        {
            // the chest was opened before the game was left
            yield break;
        }
        else if (resumed)
        {
            yield return Say(L.T("tuto.25"));
            yield return Do(() => Guide(L.T("tuto.26"), ChestButton()), () => ChestButton() != null);
        }

        yield return Do(ChestGuide,
            () => LootOpened());
        yield return Say(
            L.T("tuto.28"),
            L.T("tuto.29"));
        LootPanel.instance.ClosePanel();
        // other chests may be left: the next steps need the screen without the drawer
        if (ChestDrawer.instance != null) ChestDrawer.instance.Close();
    }

    private IEnumerator Equip()
    {
        // chosen once: with another weapon in the inventory, the one taken off must not be asked for next
        Item machete = Machete();
        if (machete == null) yield break;
        yield return Say(L.T("tuto.30"));
        TeamPanel team = TeamPanel.instance;
        InventoryPanel inventory = InventoryPanel.instance;
        yield return Do(() =>
        {
            if (inventory.IsShown && inventory.IsEquipMode)
            {
                // what the machete changes is shown next to it, with the button that equips it
                RectTransform tooltip = inventory.TooltipOf(machete);
                if (tooltip != null) return Guide(L.T("tuto.equip_button"), tooltip);
                return Guide(L.T("tuto.31"), inventory.PanelOf(machete));
            }
            if (team.IsShown)
            {
                if (team.Selected != KENTUCKY) return Guide(L.T("tuto.32"), team.PortraitOf(KENTUCKY));
                return Guide(L.T("tuto.33"), team.SlotOf(Equipment.SLOT_WEAPON));
            }
            if (CrewMenu.IsOpen) return Guide(L.T("tuto.34"), CrewMenu.TeamButton);
            return Guide(L.T("tuto.35"), CrewButton());
        }, () => CharacterManager.Instance.Get(KENTUCKY)?.Equipped(Equipment.SLOT_WEAPON)?.id == machete.id);
        while (!team.IsShown) yield return null;
        yield return Say(L.T("tuto.36"));
    }

    private IEnumerator Sell()
    {
        if (Trinkets().Count == 0) yield break;
        yield return Say(L.T("tuto.37"));
        InventoryPanel inventory = InventoryPanel.instance;
        yield return Do(() =>
        {
            if (inventory.IsShown && !inventory.IsEquipMode)
            {
                if (!inventory.IsListed(ItemCategory.Treasure))
                    return Guide(L.T("tuto.treasure_tab"), inventory.TabOf(ItemCategory.Treasure));
                if (!inventory.sellMode) return Guide(L.T("tuto.38"), inventory.sellModeButton.GetComponent<RectTransform>());
                Item toCheck = Trinkets().FirstOrDefault(item => !inventory.IsChecked(item));
                if (toCheck != null) return Guide(L.T("tuto.39"), inventory.ToggleOf(toCheck));
                return Guide(L.T("tuto.40"), inventory.sellYesButton.GetComponent<RectTransform>());
            }
            return Guide(L.T("tuto.41"), InventoryButton());
        }, () => Trinkets().Count == 0);
        // the message of the sale is closed by the player first
        while (MessagePanel.instance.messagePanel.activeInHierarchy) yield return null;
        yield return Say(L.T("tuto.42"));
    }

    private IEnumerator Summon()
    {
        summonPending = true;
        summoned = false;
        RecruitPanel recruit = RecruitPanel.instance;
        yield return Do(() =>
        {
            if (CrewMenu.IsOpen) return Guide(L.T("tuto.43"), CrewMenu.RecruitButton);
            return Guide(L.T("tuto.44"), CrewButton());
        }, () => recruit.IsShown);
        yield return Say(
            L.T("tuto.45"),
            L.T("tuto.46"));
        float nextLoad = 0f;
        yield return Do(() =>
        {
            if (recruit.IsShown && !recruit.HasPortal)
            {
                // the portals could not be read: the button stays disabled until they are
                if (Time.unscaledTime >= nextLoad && !CharacterManager.Instance.isBusy)
                {
                    nextLoad = Time.unscaledTime + 3f;
                    recruit.LoadPortals();
                }
                return Guide(L.T("tuto.47"), null);
            }
            if (recruit.IsShown) return Guide(L.T("tuto.48"),
                recruit.SingleButton);
            if (CrewMenu.IsOpen) return Guide(L.T("tuto.43"), CrewMenu.RecruitButton);
            return Guide(L.T("tuto.49"), CrewButton());
        }, () => summoned && !SummonAnimation.IsPlaying);
        yield return Say(L.T("tuto.50"));
    }

    /// <summary>
    /// The end of the tutorial: a whole game of the mine, with the character the player wants. The mine explains itself
    /// (MineGuide), and so does its bill; Marius only leads there, and waits until the return screen is closed.
    /// </summary>
    private IEnumerator Mine()
    {
        if (!CharacterManager.Instance.characters.Exists(character => character.IsAvailable)) yield break;
        yield return Say(
            L.T("tuto.mine.1"),
            L.T("tuto.mine.2"));
        while (!mineSettled && mineFailures < maxMineFailures)
        {
            yield return Do(() =>
            {
                // the server is opening the mine
                if (MineManager.Instance.isBusy) return Guide(L.T("tuto.mine.choose"), null);
                if (CharacterChooser.IsOpen) return Guide(L.T("tuto.mine.choose"), CharacterChooser.Window);
                if (ExpeditionMenu.IsOpen) return Guide(L.T("tuto.mine.menu"), ExpeditionMenu.MineButton);
                return Guide(L.T("tuto.mine.button"), ExpeditionButton());
            }, () => Match3Panel.IsOpen || mineFailures >= maxMineFailures);
            // the whole screen belongs to the game
            overlay.Hide();
            while (Match3Panel.IsOpen) yield return null;
        }
        yield return Say(L.T(mineSettled ? "tuto.mine.back" : "tuto.mine.closed"));
    }

    private IEnumerator Farewell()
    {
        yield return Say(
            L.T("tuto.51"),
            L.T("tuto.52"),
            L.T("tuto.53"));
    }

    // ---- what the steps are made of

    /// <summary>What Marius says, line after line: the game is paused until the player read them all.</summary>
    private IEnumerator Say(params string[] lines)
    {
        foreach (string text in lines)
        {
            bool next = false;
            overlay.Talk(text, () => next = true);
            while (!next) yield return null;
        }
    }

    /// <summary>What Marius asks for, until done: guide tells, at each frame, what to touch and what he says.</summary>
    private IEnumerator Do(Func<KeyValuePair<string, RectTransform>> guide, Func<bool> done)
    {
        while (!done())
        {
            KeyValuePair<string, RectTransform> now = guide();
            overlay.Point(now.Key, () => guide().Value);
            yield return null;
        }
    }

    private static KeyValuePair<string, RectTransform> Guide(string text, RectTransform target)
    {
        return new KeyValuePair<string, RectTransform>(text, target);
    }

    private IEnumerator SetStep(int step)
    {
        yield return NetworkManager.Instance.PostJson(NetworkManager.tutorialStepEndPoint, new TutorialStepRequest { step = step },
            (status, text) => { if (status != 200) Debug.LogWarning("Tutorial step " + step + " not saved (" + status + ") : " + text); });
    }

    // ---- what is pointed at

    private static Expedition TutorialExpedition()
    {
        return ExpeditionManager.instance.expeditionList.FirstOrDefault(e => e.tutorial);
    }

    private static RectTransform RunPanel(Expedition expedition)
    {
        return expedition.panelRun != null ? expedition.panelRun.GetComponent<RectTransform>() : null;
    }

    /// <summary>The chest of the expedition of Kentucky, back home; null while it is not back.</summary>
    private static RectTransform ChestButton()
    {
        LootButton chest = ExpeditionManager.instance.LootPanelGrid.GetComponentsInChildren<LootButton>()
            .FirstOrDefault(b => b.ex != null && b.ex.character != null && b.ex.character.num == KENTUCKY);
        return chest != null ? chest.GetComponent<RectTransform>() : null;
    }

    /// <summary>The chest is in the drawer: its tab is pointed at first, then the chest once the drawer is open.</summary>
    private static KeyValuePair<string, RectTransform> ChestGuide()
    {
        RectTransform chest = ChestButton();
        RectTransform target = chest != null ? ChestDrawer.PointAt(chest) : null;
        return Guide(L.T(target == chest ? "tuto.27" : "tuto.drawer"), target);
    }

    private static bool LootOpened()
    {
        LootPanel loot = LootPanel.instance;
        return loot.lootPanel.activeInHierarchy && loot.listObject.childCount > 0 && !Loader.instance.loading;
    }

    /// <summary>The machete of the chest while it is in the inventory: the first weapon there.</summary>
    private static Item Machete()
    {
        return Inventory.Instance.Items.FirstOrDefault(item => item.IsEquipable && item.Slot == Equipment.SLOT_WEAPON);
    }

    private static List<Item> Trinkets()
    {
        return Inventory.Instance.Items.Where(item => !item.IsEquipable && trinkets.Contains((item.graphicsId, item.price))).ToList();
    }

    private static RectTransform ExpeditionButton()
    {
        return MenuButton(SendExpeditionPanel.instance, "OpenExpeditionMenu");
    }

    private static RectTransform CrewButton()
    {
        return MenuButton(TeamPanel.instance, "Show");
    }

    private static RectTransform InventoryButton()
    {
        return MenuButton(InventoryPanel.instance, "Show");
    }

    private static readonly Dictionary<string, RectTransform> menuButtons = new Dictionary<string, RectTransform>();

    /// <summary>
    /// The button of the main menu bound in the scene to this method of this panel; a button of the panel itself (one
    /// closing it) is not one of the menu.
    /// </summary>
    private static RectTransform MenuButton(MonoBehaviour panel, string method)
    {
        string key = panel.GetType().Name + "." + method;
        if (menuButtons.TryGetValue(key, out RectTransform known) && known != null) return known;
        Transform inside = panel is Panel shown && shown.panel != null ? shown.panel.transform : null;
        foreach (Button button in FindObjectsOfType<Button>(true))
        {
            if (inside != null && button.transform.IsChildOf(inside)) continue;
            Button.ButtonClickedEvent click = button.onClick;
            for (int i = 0; i < click.GetPersistentEventCount(); i++)
            {
                if (click.GetPersistentTarget(i) == panel && click.GetPersistentMethodName(i) == method)
                {
                    RectTransform found = button.GetComponent<RectTransform>();
                    menuButtons[key] = found;
                    return found;
                }
            }
        }
        return null;
    }
}

/// <summary>The step of the tutorial the player reached, as the server says (GET tutorial).</summary>
public class TutorialAPI
{
    public int step;
    public bool done;
    public int character;
    public int floors;
    public int recruitCost;
}

public class TutorialStepRequest
{
    public int step;
}

public class TutorialRecruitRequest
{
    public string portal;
}
