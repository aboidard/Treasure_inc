using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A question before something that cannot be undone; a touch beside it is a no.</summary>
public class ConfirmWindow : MonoBehaviour
{
    public Text title;
    public Text text;
    public Button yesButton;
    public Text yesText;
    public Button cancelButton;

    private Action onYes;

    public bool IsOpen => gameObject.activeInHierarchy;

    public void Prepare()
    {
        cancelButton.onClick.AddListener(Cancel);
        TouchBeside.Closes(gameObject, Cancel);
        yesButton.onClick.AddListener(() =>
        {
            gameObject.SetActive(false);
            onYes();
        });
    }

    public void Ask(string title, string text, string yes, Action onYes)
    {
        this.title.text = title;
        this.text.text = text;
        yesText.text = yes;
        this.onYes = onYes;
        gameObject.SetActive(true);
        SoundManager.Play(Sfx.PanelOpen);
    }

    public void Cancel()
    {
        gameObject.SetActive(false);
    }
}
