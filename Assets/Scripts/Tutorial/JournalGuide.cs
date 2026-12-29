using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// "Take me there": Marius leads the player to the screen of a step of a journal (JournalPanel). Unlike the tutorial, the
/// player leaves him whenever they want, with the button of his box. A step is guided when it is in the list below, by
/// the ids of its journal and its own; another one has no button.
/// </summary>
public class JournalGuide : MariusScript
{
    private static readonly Dictionary<string, Func<JournalGuide, IEnumerator>> guides = new Dictionary<string, Func<JournalGuide, IEnumerator>>
    {
        { "tutorial.sell", guide => guide.Sell() },
        { "tutorial.summon", guide => guide.Summon() },
        { "tutorial.mine", guide => guide.Mine() },
        { "tutorial.forge", guide => guide.Forge() },
        { "tutorial.explore", guide => guide.Explore() },
        { "tutorial.raid", guide => guide.Raid() },
        { "tutorial.arena", guide => guide.Arena() },
    };

    // an answer of the server awaited longer than this is done without
    private const float patience = 6f;
    // the place of the tab of the items in the forge (ForgePanel)
    private const int forgeItemsTab = 2;

    private static JournalGuide instance;

    public static bool IsRunning => instance != null;

    public static bool Exists(string journal, string step) => guides.ContainsKey(journal + "." + step);

    public static void Begin(string journal, string step)
    {
        if (IsRunning || TutorialManager.IsRunning || !guides.TryGetValue(journal + "." + step, out var guide)) return;
        Navigation.CloseAll();
        instance = new GameObject("JournalGuide").AddComponent<JournalGuide>();
        instance.StartCoroutine(instance.Run(guide));
    }

    private IEnumerator Run(Func<JournalGuide, IEnumerator> guide)
    {
        overlay = TutorialOverlay.Create();
        overlay.LetLeave(L.T("journal.leave"), Close);
        yield return guide(this);
        Close();
    }

    /// <summary>The player leaves him with the Back key, as with the button of his box.</summary>
    public static void Leave()
    {
        if (instance != null) instance.Close();
    }

    private void Close()
    {
        if (instance == this) instance = null;
        overlay.Hide();
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (overlay != null) Destroy(overlay.gameObject);
    }

    /// <summary>To a screen of the bar.</summary>
    /// <param name="tab">what he says of its tab</param>
    /// <param name="screenName">what he says of its button, once the tab is open</param>
    private IEnumerator To(GameScreen screen, string tab, string screenName, Func<bool> done)
    {
        yield return Do(() => GuideTo(screen, tab, screenName), done);
    }

    private static List<Item> Treasures() =>
        Inventory.Instance.Items.Where(item => ItemCategories.Of(item) == ItemCategory.Treasure).ToList();

    private IEnumerator Sell()
    {
        int before = Treasures().Count;
        if (before == 0)
        {
            yield return Say(L.T("journal.tutorial.sell.none"));
            yield break;
        }
        yield return Say(L.T("tuto.37"));
        InventoryPanel inventory = InventoryPanel.instance;
        yield return Do(() =>
        {
            if (!inventory.IsShown || inventory.IsEquipMode) return GuideTo(GameScreen.Inventory, "tuto.41", "tuto.stock.inventory");
            if (!inventory.IsListed(ItemCategory.Treasure))
                return Guide(L.T("tuto.treasure_tab"), inventory.TabOf(ItemCategory.Treasure));
            if (!inventory.sellMode) return Guide(L.T("tuto.38"), inventory.sellModeButton.GetComponent<RectTransform>());
            if (!inventory.AnyChecked) return Guide(L.T("journal.tutorial.sell.pick"), inventory.ListArea);
            return Guide(L.T("journal.tutorial.sell.yes"), inventory.sellYesButton.GetComponent<RectTransform>());
        }, () => Treasures().Count < before);
    }

    private IEnumerator Summon()
    {
        RecruitPanel recruit = RecruitPanel.instance;
        yield return To(GameScreen.Recruit, "tuto.35", "tuto.43", () => recruit.IsShown);
        yield return Say(L.T("tuto.45"), L.T("tuto.46"));
        // the portals are read when the panel opens
        float nextLoad = Time.unscaledTime + 3f;
        yield return Do(() =>
        {
            if (Time.unscaledTime >= nextLoad && !CharacterManager.Instance.isBusy)
            {
                nextLoad = Time.unscaledTime + 3f;
                recruit.LoadPortals();
            }
            return Guide(L.T("tuto.47"), null);
        }, () => recruit.HasPortal);
        if (!recruit.CanPaySingle)
        {
            yield return Say(L.T("journal.tutorial.summon.poor"));
            yield break;
        }
        yield return Do(() => recruit.IsShown ? Guide(L.T("journal.tutorial.summon.draw"), recruit.SingleButton)
            : GuideTo(GameScreen.Recruit, "tuto.49", "tuto.43"), () => SummonAnimation.IsPlaying);
        while (SummonAnimation.IsPlaying) yield return null;
        yield return Say(L.T("tuto.50"));
    }

    private static bool SomebodyAvailable => CharacterManager.Instance.characters.Exists(character => character.IsAvailable);

    private IEnumerator Mine()
    {
        if (!SomebodyAvailable)
        {
            yield return Say(L.T("journal.tutorial.nobody"));
            yield break;
        }
        yield return Say(L.T("tuto.mine.1"), L.T("tuto.mine.2"));
        yield return Do(() =>
        {
            // the server is opening the mine
            if (MineManager.Instance.isBusy) return Guide(L.T("tuto.mine.choose"), null);
            if (CharacterChooser.IsOpen) return Guide(L.T("tuto.mine.choose"), CharacterChooser.Window);
            return GuideTo(GameScreen.Mine, "tuto.mine.button", "tuto.mine.menu");
        }, () => Match3Panel.IsOpen);
        // the mine explains itself (MineGuide)
    }

    private IEnumerator Forge()
    {
        if (ForgeManager.Instance.costs == null)
        {
            bool answered = false;
            ForgeManager.Instance.LoadCosts(ok => answered = true);
            float until = Time.unscaledTime + patience;
            overlay.Wait();
            while (!answered && Time.unscaledTime < until) yield return null;
        }
        List<Item> ready = Inventory.Instance.Items.Where(item => Equipment.CanForge(item)
            && ForgeManager.Instance.CostOf(item) >= 0 && ForgeManager.Instance.CostOf(item) <= Inventory.Instance.CurrentMoney
            && ForgeManager.Instance.HasMaterialsFor(item)).ToList();
        // what the mine of the journal gave: two ingots and an old shield
        bool gift = ready.Exists(item => ForgeManager.Instance.KindOf(item) == "shield" && item.rarity == Rarity.Common);
        string line = gift ? "journal.tutorial.forge.gift" : "journal.tutorial.forge.menu";
        ForgePanel forge = ForgePanel.instance;
        yield return To(GameScreen.Forge, "tuto.stock", line, () => forge.IsShown);
        if (ready.Count == 0)
        {
            yield return Say(L.T("journal.tutorial.forge.missing"));
            yield break;
        }
        yield return Do(() => Guide(L.T("journal.tutorial.forge.tab"), forge.tabs.tabs[forgeItemsTab].button.GetComponent<RectTransform>()),
            () => !forge.IsShown || forge.tabs.Index == forgeItemsTab);
        yield return Say(L.T("journal.tutorial.forge.list"));
    }

    private IEnumerator Explore()
    {
        SendExpeditionPanel send = SendExpeditionPanel.instance;
        yield return To(GameScreen.Story, "tuto.16", "tuto.15", () => send.IsShown);
        yield return Say(L.T("journal.tutorial.explore.1"), L.T("journal.tutorial.explore.2"));
    }

    private IEnumerator Raid()
    {
        bool answered = false;
        List<GameEventAPI> events = null;
        StartCoroutine(EventsWindow.Read(read =>
        {
            answered = true;
            events = read;
        }));
        float until = Time.unscaledTime + patience;
        overlay.Wait();
        while (!answered && Time.unscaledTime < until) yield return null;
        List<GameEventAPI> raids = events?.FindAll(ev => ev.IsRaid) ?? new List<GameEventAPI>();
        if (raids.Count == 0)
        {
            yield return Say(L.T("journal.tutorial.raid.closed"));
            yield break;
        }
        yield return To(GameScreen.Events, "tuto.16", "journal.tutorial.raid.menu", () => Navigation.Current == GameScreen.Events);
        yield return Say(L.F("journal.tutorial.raid.here", raids.Min(raid => Mathf.Max(1, raid.partySize))));
    }

    private IEnumerator Arena()
    {
        if (!ArenaManager.IsOpen || ArenaPanel.instance == null)
        {
            yield return Say(L.T("journal.tutorial.arena.closed"));
            yield break;
        }
        yield return To(GameScreen.Arena, "tuto.16", "journal.tutorial.arena.menu", () => ArenaPanel.instance.IsShown);
        yield return Say(CharacterManager.Instance.characters.Count < ArenaDraft.SIZE
            ? L.F("journal.tutorial.arena.few", ArenaDraft.SIZE) : L.T("journal.tutorial.arena.here"));
    }
}
