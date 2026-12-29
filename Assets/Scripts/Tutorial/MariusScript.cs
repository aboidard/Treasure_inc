using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What the scenes led by Marius are made of (TutorialManager, JournalGuide): he says something (Say), or asks for
/// something until it is done (Do), on a TutorialOverlay; and the tabs he points at.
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

    /// <summary>What to touch to get to a screen: its tab in the bar, then its button when the tab is already open.</summary>
    /// <param name="tab">what he says of the tab</param>
    /// <param name="screenName">what he says of the button of the screen</param>
    protected static KeyValuePair<string, RectTransform> GuideTo(GameScreen screen, string tab, string screenName)
    {
        return Guide(L.T(Navigation.HasSubTab(screen) ? screenName : tab), Navigation.ButtonTo(screen));
    }
}
