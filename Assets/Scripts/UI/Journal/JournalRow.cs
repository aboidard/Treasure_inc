using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A step of a journal in JournalPanel: ticked or not, with its reward, or the button that takes it. Touched, a step to
/// do opens: what to do, its reward, and "Take me there" when the step has a guide.
/// Laid out in the prefab of the panel; the code copies and fills it.
/// </summary>
public class JournalRow : MonoBehaviour
{
    public LayoutElement layout;
    public float closedHeight = 94f;
    public float openHeight = 312f;
    [Tooltip("Touching the line opens it, or closes it")]
    public Button line;
    public GameObject check;
    public Image icon;
    public Text title;
    [Tooltip("\"1/3\", or \"Done\"")]
    public Text state;
    public JournalGifts gifts;
    public Button claimButton;
    [Tooltip("Only while the step is open")]
    public GameObject border;
    public GameObject details;
    public Text explanation;
    public Text rewardTitle;
    public JournalGifts detailedGifts;
    public Button goButton;

    public void Show(JournalAPI journal, JournalStepAPI step, bool open, Action onTouch, Action onClaim, Action onGo)
    {
        layout.preferredHeight = open ? openHeight : closedHeight;
        check.SetActive(step.completed);
        icon.sprite = JournalTexts.Icon(journal, step);
        icon.color = new Color(1f, 1f, 1f, step.claimed ? 0.55f : 1f);
        title.text = JournalTexts.Step(journal, step);
        SkinText.Set(title, open ? SkinColor.Highlight : step.claimed ? SkinColor.TextSecondary : SkinColor.TextOnRow);

        bool counted = open && step.goal > 1;
        state.gameObject.SetActive(step.claimed || counted);
        state.text = step.claimed ? L.T("journal.done") : step.progress + "/" + step.goal;
        SkinText.Set(state, step.claimed ? SkinColor.Good : SkinColor.TextOnRow);
        gifts.gameObject.SetActive(!step.completed && !open);
        if (!step.completed && !open) gifts.Show(step.reward);

        claimButton.gameObject.SetActive(step.IsClaimable);
        claimButton.GetComponentInChildren<Text>(true).text = L.T("journal.claim");
        claimButton.onClick.AddListener(() => onClaim());
        line.interactable = !step.completed;
        line.onClick.AddListener(() => onTouch());

        border.SetActive(open);
        details.SetActive(open);
        if (!open) return;
        explanation.text = JournalTexts.Explanation(journal, step);
        rewardTitle.text = L.T("journal.reward");
        detailedGifts.Show(step.reward);
        goButton.gameObject.SetActive(onGo != null);
        goButton.GetComponentInChildren<Text>(true).text = L.T("journal.go");
        if (onGo != null) goButton.onClick.AddListener(() => onGo());
    }
}
