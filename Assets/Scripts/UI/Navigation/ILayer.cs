using UnityEngine;

/// <summary>The screens of the bar of tabs, of which one at most is open; None for a window, or for the hideout.</summary>
public enum GameScreen { None, Inventory, Forge, Showcase, Team, Recruit, Story, Mine, Events, Arena, Shop }

/// <summary>Something that opens over the hideout and that Navigation knows of: a screen of the bar, or a window.</summary>
public interface ILayer
{
    /// <summary>Which screen of the bar it is; None for a window, which leaves the screen under it open.</summary>
    GameScreen ScreenId { get; }

    bool IsShown { get; }

    /// <summary>The frame, with the cross on its corner.</summary>
    RectTransform Frame { get; }

    /// <summary>The Back key, inside of it: true when there was something to go back to (a page, a tooltip).</summary>
    bool GoBack();

    /// <summary>The player closes it: the cross, a touch beside it, the Back key.</summary>
    void Dismiss();

    /// <summary>Closes it without a sound: another one takes its place.</summary>
    void Close();
}
