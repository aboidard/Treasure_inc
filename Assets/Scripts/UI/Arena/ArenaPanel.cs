using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The arena, a screen of the tab "Partir" (Navigation): six pages, one shown at a time (ArenaPage), and four windows
/// over them. Teams of five characters fight those of other players, who need not be there.
/// The whole layout is the prefab Resources/Prefabs/ArenaPanel: places, sizes, colors and the models of the lists are
/// set in the editor; the code only fills them. Its French texts are those of strings.csv, translated when it opens.
/// The fights and the opponents come from the server (ArenaManager), which keeps the power of the teams for itself.
/// </summary>
public class ArenaPanel : Panel
{
    private const string Prefab = "Prefabs/ArenaPanel";

    public static ArenaPanel instance;

    [Header("Pages")]
    public ArenaHomePage home;
    public ArenaTeamPage team;
    public ArenaTrainingPage training;
    public ArenaFightPage fight;
    public ArenaJournalPage journal;
    public ArenaRankingPage ranking;
    public Text status;

    [Header("Windows")]
    public ArenaSkillsWindow skills;
    public ArenaStudyWindow study;
    public ArenaResultWindow result;
    public ConfirmWindow confirm;

    [Header("Chests, from common to legendary")]
    public Sprite[] closedChests;
    [Tooltip("The same ones, open; there is none for the legendary")]
    public Sprite[] openChests;

    [Header("Dummies: easy, balanced, hard")]
    public Sprite[] dummies;

    private ArenaPage[] Pages => new ArenaPage[] { home, team, training, fight, journal, ranking };

    /// <summary>Puts the arena of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static ArenaPanel Create(GameObject crewPanel)
    {
        ArenaPanel model = Resources.Load<ArenaPanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no arena");
            return null;
        }
        Transform source = crewPanel.transform;
        ArenaPanel arena = Instantiate(model, source.parent, false);
        arena.name = "ArenaPanel";
        arena.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
        return arena;
    }

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
        foreach (Text text in GetComponentsInChildren<Text>(true)) text.text = L.FromSource(text.text);
        foreach (ArenaPage page in Pages) page.Prepare(this);
        skills.Prepare(this);
        study.Prepare(this);
        result.Prepare(this);
        confirm.Prepare();
    }

    public override GameScreen ScreenId => GameScreen.Arena;

    /// <summary>A fight is being played: it takes the whole screen, and is only left after a question.</summary>
    public bool IsFighting => IsShown && fight.gameObject.activeInHierarchy && fight.IsPlaying;

    /// <summary>The windows first, then the pages, back to the one they were opened from.</summary>
    public override bool GoBack()
    {
        if (confirm.IsOpen) confirm.Cancel();
        else if (skills.gameObject.activeSelf) skills.Close();
        else if (result.gameObject.activeSelf) result.Leave();
        else if (study.gameObject.activeSelf) study.Close();
        else if (IsFighting) AskToLeave();
        else
        {
            foreach (ArenaPage page in Pages)
            {
                if (page.gameObject.activeSelf) return page.GoBack();
            }
            return false;
        }
        return true;
    }

    public override void Dismiss()
    {
        if (IsFighting) AskToLeave();
        else base.Dismiss();
    }

    private void AskToLeave()
    {
        confirm.Ask(L.T("arena.leave.title"), L.T(fight.IsTraining ? "arena.leave.training" : "arena.leave.text"),
            L.T("arena.leave"), () => fight.Leave());
    }

    /// <summary>Opens the arena, unless it is already open.</summary>
    public void OpenArena()
    {
        if (!IsOpen()) Show();
    }

    protected override void WillShow()
    {
        CloseWindows();
        // a fight left before its end counted all the same: the points tell
        ShowPage(null);
        team.mode = ArenaTeamPage.Mode.Enrol;
        status.text = L.T("common.loading");
        Reload(() => ShowPage(HasTeam ? (ArenaPage)home : team));
    }

    private static bool HasTeam => ArenaManager.Instance.state.team != null;

    private int reloads;

    /// <summary>Reads the arena again, and the characters the first time, then calls next if the panel is still open.</summary>
    public void Reload(System.Action next)
    {
        int asked = ++reloads;
        ArenaManager.Instance.Load(ok =>
        {
            // closed, or closed and opened again: only the last answer counts
            if (!IsOpen() || asked != reloads) return;
            if (!ok || !ArenaManager.Instance.state.open)
            {
                ShowPage(null);
                status.text = L.T(ok || !ArenaManager.IsOpen ? "arena.error.closed" : "arena.error.failed");
                return;
            }
            if (CharacterManager.Instance.loaded) Ready(next);
            else CharacterManager.Instance.Refresh(read =>
            {
                if (IsOpen() && asked == reloads && read) Ready(next);
            });
        });
    }

    private void Ready(System.Action next)
    {
        ArenaDraft.Load(ArenaManager.Instance.state.team);
        next();
    }

    /// <summary>Shows one page, filled again; null for none.</summary>
    public void ShowPage(ArenaPage page)
    {
        status.text = "";
        foreach (ArenaPage other in Pages) if (other != page) other.gameObject.SetActive(false);
        if (page == null) return;
        page.gameObject.SetActive(true);
        page.Render();
    }

    public void ShowTeam(ArenaTeamPage.Mode mode)
    {
        team.mode = mode;
        ShowPage(team);
    }

    private void CloseWindows()
    {
        skills.gameObject.SetActive(false);
        study.gameObject.SetActive(false);
        result.gameObject.SetActive(false);
        confirm.gameObject.SetActive(false);
    }

    /// <summary>Attacks an opponent, after a warning when it would settle the team of the week.</summary>
    public void Attack(ArenaOpponentAPI opponent)
    {
        if (ArenaManager.Instance.state.locked) Fight(opponent);
        else confirm.Ask(L.T("arena.first.title"), L.T("arena.first.text"), L.T("arena.attack"), () => Fight(opponent));
    }

    private void Fight(ArenaOpponentAPI opponent)
    {
        ArenaManager.Instance.Attack(opponent, attack =>
        {
            if (!IsOpen()) return;
            if (attack == null)
            {
                // the opponents changed, or no attack is left: show those of now
                Reload(() => ShowPage(home));
                return;
            }
            study.gameObject.SetActive(false);
            ShowPage(fight);
            fight.PlayAttack(attack, opponent.DisplayName);
        });
    }

    /// <summary>Tries the team being made up on dummies.</summary>
    public void Train(string level)
    {
        ArenaManager.Instance.Train(ArenaDraft.Team, level, training =>
        {
            if (training == null || !IsOpen()) return;
            ShowPage(fight);
            fight.PlayTraining(training);
        });
    }

    /// <summary>Opens a chest of the week that is won, and shows what it held.</summary>
    public void OpenChest(int chest)
    {
        Rarity rarity = ParseRarity(ArenaManager.Instance.state.chests[chest].rarity);
        ArenaManager.Instance.OpenChest(chest, items =>
        {
            if (!IsOpen()) return;
            result.gameObject.SetActive(false);
            Reload(() => ShowPage(home));
            if (items == null) return;
            SoundManager.Play(rarity == Rarity.Epic ? Sfx.ChestEpic : rarity == Rarity.Rare ? Sfx.ChestRare : Sfx.ChestUncommon);
            LootPanel.instance.ShowItems(L.T("arena.chest"), items);
        });
    }

    private static readonly Rarity[] rarities = { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legendary };

    public static Rarity ParseRarity(string rarity) => (Rarity)System.Enum.Parse(typeof(Rarity), rarity, true);

    public Sprite Chest(string rarity, bool open = false)
    {
        Sprite[] chests = open ? openChests : closedChests;
        return chests[Mathf.Min(System.Array.IndexOf(rarities, ParseRarity(rarity)), chests.Length - 1)];
    }

    public Sprite Dummy(string level) => dummies[Mathf.Max(0, System.Array.IndexOf(ArenaText.Levels, level))];

    /// <summary>A copy of the model of a list, shown after the others.</summary>
    public static T Copy<T>(T model) where T : Component
    {
        T copy = Instantiate(model, model.transform.parent, false);
        copy.gameObject.SetActive(true);
        return copy;
    }

    /// <summary>Empties a list, but for its model, which is hidden.</summary>
    public static void Clear(Component model)
    {
        model.gameObject.SetActive(false);
        foreach (Transform child in model.transform.parent)
        {
            if (child == model.transform) continue;
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
}
