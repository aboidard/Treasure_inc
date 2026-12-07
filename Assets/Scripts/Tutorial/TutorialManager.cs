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
///   6 farewell    Marius leaves the player to it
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

    /// <summary>The trinkets of the chest of the tutorial, those Marius has sold.</summary>
    private static readonly string[] trinkets =
    {
        "Pièces de monnaie très anciennes", "Carte au trésor du parking", "Gérard, ver de terre sacré", "Parchemin maudit",
    };

    private static TutorialManager instance;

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
            if (state == null) yield return Say("Impossible de joindre le bureau. Touchez l'écran, on réessaie.");
        }
        if (state.done)
        {
            Close();
            yield break;
        }
        recruitCost = state.recruitCost;
        while (!CharacterManager.Instance.loaded)
        {
            overlay.Wait();
            bool answered = false;
            CharacterManager.Instance.Refresh(ok => answered = true);
            while (!answered) yield return null;
            if (!CharacterManager.Instance.loaded) yield return Say("Vos aventuriers ne répondent pas. Touchez l'écran, on réessaie.");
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
        yield return Farewell();
        yield return SetStep(DONE);
        Close();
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
            "Ah ! Vous voilà enfin ! Marius, fondateur de Treasure Inc. 87 ans, dont 60 passés dans des temples qui ne voulaient pas de moi.",
            "Treasure Inc. récupère des objets anciens. Les musées appellent ça du « pillage ». Nous, on dit « relocalisation patrimoniale non sollicitée ».",
            "Notre ancien PDG a ouvert un coffre maudit la semaine dernière. Enfin… c'est surtout le coffre qui l'a ouvert.",
            "Le conseil d'administration, c'est-à-dire moi et un perroquet, a donc publié une annonce : « Cherche PDG. Expérience non requise. Survie non garantie. »",
            "Vous êtes le seul à avoir répondu. Félicitations, la société est à vous !",
            "Le métier : envoyer des aventuriers dans des endroits dangereux, revendre ce qu'ils rapportent, et en recruter de plus solides.",
            "Assez parlé, je vous montre. Mon genou n'aime pas attendre.");
    }

    private IEnumerator SendExpedition()
    {
        sendsExpedition = true;
        SendExpeditionPanel send = SendExpeditionPanel.instance;
        yield return Do(() =>
        {
            if (ExpeditionMenu.IsOpen)
                return Guide("« Histoire ». Les évènements, ce sera pour quand vous saurez lire une carte.", ExpeditionMenu.StoryButton);
            return Guide("Touchez le bouton « Expédition ». Le gros, là. Non, pas l'autre.", ExpeditionButton());
        }, () => send.IsShown);

        send.ShowTutorialLocation();
        yield return Say(
            "Voici " + send.location.name + ". Gratuit, peu dangereux, et l'assurance ne nous y rembourse plus. Parfait pour débuter.",
            "Pour une première, deux étages suffiront. Je ne voudrais pas vous traumatiser dès le premier jour.");

        yield return Do(() =>
        {
            if (CharacterChooser.IsOpen)
                return Guide("Et voici Kentucky Johanes, notre meilleur élément. Il a peur des serpents, des araignées, du noir et des chèvres. Mais quelle motivation !",
                    CharacterChooser.EntryOf(KENTUCKY));
            if (send.IsShown) return Guide("Touchez « Envoyer ».", send.SendButton);
            if (ExpeditionMenu.IsOpen) return Guide("« Histoire », je vous dis.", ExpeditionMenu.StoryButton);
            return Guide("Le bouton « Expédition », s'il vous plaît.", ExpeditionButton());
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
            yield return Say("Kentucky descend dans les profondeurs. Touchez son expédition pour l'encourager : il marche plus vite quand on le regarde. Comme mon chat.");
            yield return Do(() => Guide("Encouragez-le ! Tapotez, tapotez !", RunPanel(expedition)), () => met.Count >= 1);
            yield return Say(
                "Une barricade ! Kentucky va la démolir. Il est très doué pour casser des choses, demandez au musée du Caire.",
                "Ça ne fait que lui prendre du temps. Les monstres, en revanche…");
            holdsEncounter = false;
            yield return Do(() => Guide("En avant pour le deuxième étage !", RunPanel(expedition)), () => met.Count >= 2);
            yield return Say(
                "Un monstre ! Les combats sont automatiques : vos aventuriers se battent avec leurs caractéristiques et leur équipement.",
                "Vous, vous regardez et vous priez. C'est tout un art.");
            holdsEncounter = false;
            yield return Do(() => Guide("Allez Kentucky ! Le coffre est juste là !", RunPanel(expedition)), () => ChestButton() != null);
        }
        else if (ChestButton() == null && CharacterManager.Instance.Get(KENTUCKY) != null
                 && CharacterManager.Instance.Get(KENTUCKY).IsAvailable)
        {
            // the chest was opened before the game was left
            yield break;
        }
        else if (resumed)
        {
            yield return Say("Ah, vous revoilà ! Kentucky a continué sans vous. Il fait ça, parfois.");
            yield return Do(() => Guide("Kentucky est encore en route… Patience.", ChestButton()), () => ChestButton() != null);
        }

        yield return Do(() => Guide("Il est revenu ! Et en un seul morceau, en plus. Ouvrez le coffre, je trépigne !", ChestButton()),
            () => LootOpened());
        yield return Say(
            "Regardez-moi ces merveilles ! Enfin, « merveilles »… Kentucky a aussi gagné de l'expérience. Il dit qu'il en avait déjà beaucoup.",
            "La machette, on la garde : un équipement, ça se reconnaît à son petit engrenage. Le reste, c'est de la décoration pour antiquaire crédule.");
        LootPanel.instance.ClosePanel();
    }

    private IEnumerator Equip()
    {
        // chosen once: with another weapon in the inventory, the one taken off must not be asked for next
        Item machete = Machete();
        if (machete == null) yield break;
        yield return Say("Commençons par équiper Kentucky de sa machette. Un aventurier désarmé, c'est un touriste.");
        TeamPanel team = TeamPanel.instance;
        InventoryPanel inventory = InventoryPanel.instance;
        yield return Do(() =>
        {
            if (inventory.IsShown && inventory.IsEquipMode)
                return Guide("Touchez la machette pour voir ce qu'elle change, puis touchez-la encore pour l'équiper.",
                    inventory.PanelOf(machete));
            if (team.IsShown)
            {
                if (team.Selected != KENTUCKY) return Guide("Choisissez Kentucky Johanes.", team.PortraitOf(KENTUCKY));
                return Guide("Touchez l'emplacement de l'arme, à gauche.", team.SlotOf(Equipment.SLOT_WEAPON));
            }
            if (CrewMenu.IsOpen) return Guide("« Équipe ».", CrewMenu.TeamButton);
            return Guide("Touchez le bouton de l'équipe.", CrewButton());
        }, () => CharacterManager.Instance.Get(KENTUCKY)?.Equipped(Equipment.SLOT_WEAPON)?.id == machete.id);
        while (!team.IsShown) yield return null;
        yield return Say("Superbe ! Avec ça, il coupe le beurre avec une conviction rare. Ses caractéristiques montent, et il frappe plus fort.");
    }

    private IEnumerator Sell()
    {
        if (Trinkets().Count == 0) yield break;
        yield return Say("Maintenant, les babioles. Un trésor ne sert à rien dans un placard : il sert sur un compte en banque.");
        InventoryPanel inventory = InventoryPanel.instance;
        yield return Do(() =>
        {
            if (inventory.IsShown && !inventory.IsEquipMode)
            {
                if (!inventory.sellMode) return Guide("Touchez « Vendre ».", inventory.sellModeButton.GetComponent<RectTransform>());
                Item toCheck = Trinkets().FirstOrDefault(item => !inventory.IsChecked(item));
                if (toCheck != null) return Guide("Cochez les quatre babioles. Toutes. Même Gérard.", inventory.ToggleOf(toCheck));
                return Guide("Touchez « Oui ». Adieu, Gérard.", inventory.sellYesButton.GetComponent<RectTransform>());
            }
            return Guide("Ouvrez l'inventaire.", InventoryButton());
        }, () => Trinkets().Count == 0);
        // the message of the sale is closed by the player first
        while (MessagePanel.instance.messagePanel.activeInHierarchy) yield return null;
        yield return Say("Et voilà de quoi payer une invocation ! Le musée en aurait offert le double. Mais le musée pose des questions.");
    }

    private IEnumerator Summon()
    {
        summonPending = true;
        summoned = false;
        RecruitPanel recruit = RecruitPanel.instance;
        yield return Do(() =>
        {
            if (CrewMenu.IsOpen) return Guide("« Recrutement ».", CrewMenu.RecruitButton);
            return Guide("Pour recruter, c'est encore le bouton de l'équipe.", CrewButton());
        }, () => recruit.IsShown);
        yield return Say(
            "Le Portail ! Je l'ai trouvé dans une cave à Carcassonne. On y jette de l'or, il en sort des aventuriers.",
            "D'où ils viennent ? Personne ne sait. Et franchement, personne ne demande.");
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
                return Guide("Le Portail se réveille. Un instant…", null);
            }
            if (recruit.IsShown) return Guide("Touchez « Invoquer x1 ». C'est payé avec la vente, pile ce qu'il faut. Le hasard fait bien les choses.",
                recruit.SingleButton);
            if (CrewMenu.IsOpen) return Guide("« Recrutement ».", CrewMenu.RecruitButton);
            return Guide("Le bouton de l'équipe, puis « Recrutement ».", CrewButton());
        }, () => summoned && !SummonAnimation.IsPlaying);
        yield return Say("Bienvenue à bord ! Ne touchez à rien de doré pendant votre première semaine.");
    }

    private IEnumerator Farewell()
    {
        yield return Say(
            "Voilà, vous savez tout. Enfin, tout ce dont je me souviens.",
            "Explorez, revendez, recrutez, équipez. Et ouvrez les coffres avec prudence : regardez où ça a mené votre prédécesseur.",
            "Moi, je vais faire la sieste dans le sarcophage du bureau. En cas de problème… ne me réveillez pas.");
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
        return Inventory.Instance.Items.Where(item => !item.IsEquipable && trinkets.Contains(item.name)).ToList();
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
