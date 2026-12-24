using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The cases chosen on the map of the story: up to MaxSelection of the same location, numbered in the order they are
/// touched. One touch of the scout button digs them all, and they are sent together, each with the character of the same
/// number. The server knows nothing of groups: it is asked for each case, one after the other.
/// </summary>
public partial class SendExpeditionPanel
{
    /// <summary>The most cases chosen at once: as many as the places of the grid of the expeditions.</summary>
    public const int MaxSelection = 5;

    /// <summary>The cases chosen, in their order; the last one is locationButtonSelected.</summary>
    private readonly List<LocationGridButton> selection = new List<LocationGridButton>();
    /// <summary>The case the strip under the map describes.</summary>
    private LocationGridButton caseTouched;
    /// <summary>The scouts under way: a new number when the map goes away, so that they stop there.</summary>
    private int scouting;

    /// <summary>
    /// A case that can be sent was touched: it is chosen after the others, or taken out when it already was. In the
    /// tutorial, and when no expedition can leave at all, a single case is chosen at a time, to read what it tells.
    /// </summary>
    public void TouchCase(LocationGridButton button)
    {
        caseTouched = button;
        int most = TutorialManager.SendsExpedition ? 0 : SelectionLimit(out _);
        if (most == 0)
        {
            selection.Clear();
            selection.Add(button);
        }
        else if (!selection.Remove(button))
        {
            if (selection.Count >= most)
            {
                TellLimit();
                RefreshControls();
                return;
            }
            selection.Add(button);
        }
        ShowSelection();
    }

    /// <summary>
    /// How many expeditions can leave now: the least of MaxSelection, the free places of the grid, the characters at
    /// home and what the gold pays for. reason: the key of the text telling what limits it.
    /// </summary>
    private int SelectionLimit(out string reason)
    {
        int most = MaxSelection;
        reason = "story.limit.max";
        if (CharacterManager.Instance.loaded)
        {
            int home = CharacterManager.Instance.characters.Count(c => c.IsAvailable);
            if (home < most)
            {
                most = home;
                reason = "story.limit.characters";
            }
        }
        int room = ExpeditionGridPanel.instance != null ? ExpeditionGridPanel.instance.FreeSpots() : most;
        if (room < most)
        {
            most = room;
            reason = "story.limit.room";
        }
        int cost = ExpeditionManager.instance.ComputeCost(floor, location);
        if (cost > 0 && Inventory.Instance.CurrentMoney / cost < most)
        {
            most = Mathf.Max(0, Inventory.Instance.CurrentMoney / cost);
            reason = "story.limit.gold";
        }
        return most;
    }

    private void TellLimit()
    {
        int most = SelectionLimit(out string reason);
        if (most == 0 && reason == "story.limit.gold")
        {
            // nothing can leave: told as before
            MessagePanel.instance.DisplayMessage(L.T("error.no_money.title"), L.T("expedition.error.money"));
            return;
        }
        MessagePanel.instance.DisplayMessage(L.T("story.limit.title"), L.F(reason, most));
    }

    /// <summary>The cases that cannot be sent any more leave the selection: the others are numbered again.</summary>
    private void KeepSendable()
    {
        selection.RemoveAll(button => button == null || !button.CanBeSent);
        ShowSelection();
    }

    private void ShowSelection()
    {
        locationButtonSelected = selection.LastOrDefault();
        foreach (LocationGridButton button in Cases())
        {
            int place = selection.IndexOf(button) + 1;
            if (place > 0 || button.IsSelected) button.ShowSelected(place, !TutorialManager.SendsExpedition);
        }
        RefreshControls();
    }

    // ---- the scouts

    /// <summary>The cases chosen that no scout went to yet.</summary>
    private List<LocationGridButton> ToScout()
    {
        return selection.Where(button => button != null && button.CanBeSent && !button.IsScouted).ToList();
    }

    public void OnClickScout()
    {
        if (isDiging || ExpeditionManager.instance.isSending) return;
        if (selection.Count == 0)
        {
            MessagePanel.instance.DisplayMessage(L.T("story.choose.title"), L.T("story.choose"));
            return;
        }
        List<LocationGridButton> cases = ToScout();
        if (cases.Count == 0) return;
        // nothing to scout for while nobody can leave on an expedition
        if (!CheckCharacterAvailable())
        {
            ScoutTried = true;
            return;
        }
        // on the network manager, which is always active: what a scout costs is counted even if the panel closes
        NetworkManager.Instance.StartCoroutine(Scouting(cases));
    }

    /// <summary>
    /// A scout goes to each of these cases, one after the other. They stop at the first that fails, which tells why, or
    /// when the panel closes; what the others found stays.
    /// </summary>
    private IEnumerator Scouting(List<LocationGridButton> cases)
    {
        int mine = ++scouting;
        isDiging = true;
        bool any = false;
        foreach (LocationGridButton button in cases)
        {
            if (mine != scouting || !IsShown || button == null) break;
            bool found = false;
            yield return button.Dig(ok => found = ok);
            any |= found;
            if (mine == scouting) RefreshControls();
            if (!found) break;
        }
        // the cases dug count for the quests
        if (any) QuestManager.Instance.Refresh();
        if (mine != scouting) yield break;
        isDiging = false;
        ScoutTried = true;
        RefreshControls();
    }

    // ---- several expeditions at once

    /// <summary>The player chooses as many characters as there are cases, in the same order, then they all leave.</summary>
    private void SendSelection()
    {
        // the scouts may have spent the gold of an expedition
        if (selection.Count > SelectionLimit(out _))
        {
            TellLimit();
            return;
        }
        List<LocationGridButton> cases = new List<LocationGridButton>(selection);
        List<int> caseIds = cases.Select(button => button.caseId).ToList();
        CharacterChooser.ShowParty(panel.transform, locationText, panel.GetComponent<Image>().sprite, cases.Count, party =>
        {
            if (isDiging || ExpeditionManager.instance.isSending) return;
            int? given = ChosenTreasureMap != null ? ChosenTreasureMap.id : (int?)null;
            ExpeditionManager.instance.SendExpeditions(location, floor, caseIds, party, given,
                rank => MarkSent(cases[rank]),
                all =>
                {
                    if (all)
                    {
                        DestroyGridLocation();
                        Close();
                    }
                    // the cases left behind stay chosen
                    else LoadMap();
                });
        }, "chooser.group", "chooser.send_group");
    }

    /// <summary>An expedition just left for this case: it cannot be chosen any more.</summary>
    private void MarkSent(LocationGridButton button)
    {
        if (button == null || button.State == null) return;
        button.State.exploring = true;
        button.ShowCase(button.State, button.IsVillage);
        KeepSendable();
    }
}
