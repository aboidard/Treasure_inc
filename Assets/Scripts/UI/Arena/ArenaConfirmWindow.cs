using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A question before something that cannot be undone before Monday.</summary>
public class ArenaConfirmWindow : MonoBehaviour
{
    public Text title;
    public Text text;
    public Button yesButton;
    public Text yesText;
    public Button cancelButton;

    private Action onYes;

    public void Prepare()
    {
        cancelButton.onClick.AddListener(() => gameObject.SetActive(false));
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
}
