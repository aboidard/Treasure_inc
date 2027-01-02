using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// What Marius says about the mine, once each for a player: how it works, before the first game starts, and why the
/// way back is not free, on the first return screen. Nothing to do with the steps of the main tutorial, which the
/// server keeps: here the device remembers what was said, as for the favorite characters.
/// </summary>
public class MineGuide : MonoBehaviour
{
    // "2": the gauge of the way back and the better chests came with the second version, those who heard the first one hear it once
    private const string IntroPref = "mine.guide.intro2.";
    private const string BillPref = "mine.guide.bill.";

    private TutorialOverlay overlay;

    /// <summary>What Marius says, and what he shows meanwhile (may be null).</summary>
    public struct Line
    {
        public string key;
        public RectTransform shows;

        public Line(string key, RectTransform shows = null)
        {
            this.key = key;
            this.shows = shows;
        }
    }

    /// <summary>Before the first game; onDone is called once he is finished, at once when he already said it.</summary>
    public static void Intro(Action onDone, params Line[] lines) => Once(IntroPref, onDone, lines);

    /// <summary>On the first return screen.</summary>
    public static void Bill(Action onDone, params Line[] lines) => Once(BillPref, onDone, lines);

    private static string Key(string pref) => PlayerProfile.Key(pref + NetworkManager.Instance.publicKey);

    private static void Once(string pref, Action onDone, Line[] lines)
    {
        if (PlayerPrefs.GetInt(Key(pref), 0) == 1)
        {
            onDone?.Invoke();
            return;
        }
        MineGuide guide = new GameObject("MineGuide").AddComponent<MineGuide>();
        guide.StartCoroutine(guide.Say(pref, onDone, lines));
    }

    private IEnumerator Say(string pref, Action onDone, Line[] lines)
    {
        overlay = TutorialOverlay.Create();
        foreach (Line line in lines)
        {
            bool next = false;
            RectTransform shows = line.shows;
            overlay.Talk(L.T(line.key), () => next = true, shows != null ? () => shows : (Func<RectTransform>)null);
            while (!next) yield return null;
        }
        // only once he said everything: a player who leaves in the middle hears him again
        PlayerPrefs.SetInt(Key(pref), 1);
        PlayerPrefs.Save();
        overlay.Hide();
        Destroy(gameObject);
        onDone?.Invoke();
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
    }
}
