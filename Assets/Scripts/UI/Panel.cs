using UnityEngine;

/// <summary>
/// A screen of the bar of tabs (ScreenId), or a window over the screen. Navigation knows of it from the moment it opens; its
/// cross and what closes it when the player touches beside it are the same for all.
/// </summary>
public abstract class Panel : MonoBehaviour, ILayer
{
    public GameObject panel;

    private void Start()
    {
        WillStart();
        CloseCross.Ensure(Frame);
        Close();
    }

    /// <summary>Which screen of the bar it is; None for a window.</summary>
    public virtual GameScreen ScreenId => GameScreen.None;

    public RectTransform Frame => (RectTransform)panel.transform;

    private void Open()
    {
        Navigation.Opening(this);
        Navigation.Place(this);
        panel.SetActive(true);
    }

    public void Close()
    {
        panel.SetActive(false);
    }

    public virtual void Dismiss()
    {
        Close();
        SoundManager.Play(Sfx.PanelClose);
    }

    public virtual bool GoBack() => false;

    /// <summary>Whether the panel is on the screen (the tutorial follows the screens this way).</summary>
    public bool IsShown => panel.activeInHierarchy;

    protected bool IsOpen()
    {
        return panel.activeInHierarchy;
    }

    public void Show()
    {
        if (IsOpen())
        {
            Dismiss();
            return;
        }
        Open();
        SoundManager.Play(Sfx.PanelOpen);
        WillShow();
    }

    protected virtual void WillShow()
    {
    }
    protected virtual void WillStart()
    {
    }
}