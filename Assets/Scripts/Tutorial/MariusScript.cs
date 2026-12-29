using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What the scenes led by Marius are made of (TutorialManager, JournalGuide): he says something (Say), or asks for
/// something until it is done (Do), on a TutorialOverlay; and the buttons of the main menu he points at.
/// </summary>
public abstract class MariusScript : MonoBehaviour
{
    protected TutorialOverlay overlay;

    /// <summary>What Marius says, line after line: the game is paused until the player read them all.</summary>
    protected IEnumerator Say(params string[] lines)
    {
        foreach (string text in lines) yield return SayAbout(null, text);
    }

    /// <summary>What Marius says of something on the screen, which he shows meanwhile.</summary>
    protected IEnumerator SayAbout(Func<RectTransform> shown, string text)
    {
        bool next = false;
        overlay.Talk(text, () => next = true, shown);
        while (!next) yield return null;
    }

    /// <summary>What Marius asks for, until done: guide tells, at each frame, what to touch and what he says.</summary>
    protected IEnumerator Do(Func<KeyValuePair<string, RectTransform>> guide, Func<bool> done)
    {
        while (!done())
        {
            KeyValuePair<string, RectTransform> now = guide();
            overlay.Point(now.Key, () => guide().Value);
            yield return null;
        }
    }

    protected static KeyValuePair<string, RectTransform> Guide(string text, RectTransform target)
    {
        return new KeyValuePair<string, RectTransform>(text, target);
    }

    // ---- the buttons of the main menu

    protected static RectTransform ExpeditionButton() => MenuButton(SendExpeditionPanel.instance, "OpenExpeditionMenu");

    protected static RectTransform CrewButton() => MenuButton(TeamPanel.instance, "Show");

    protected static RectTransform InventoryButton() => MenuButton(InventoryPanel.instance, "Show");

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
