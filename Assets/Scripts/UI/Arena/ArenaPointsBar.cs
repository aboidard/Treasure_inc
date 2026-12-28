using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The points of the week, the place of the player, and the chests along a bar. A chest that is won glows.</summary>
public class ArenaPointsBar : MonoBehaviour
{
    public Text points;
    public Text rank;
    public RectTransform fill;
    [Tooltip("In the order of the server; their places along the bar are set here")]
    public Image[] chests;
    public Text[] chestPoints;
    public Image[] glows;
    public Button[] buttons;

    private Action<int> onOpen;

    public void Prepare(Action<int> onOpen)
    {
        this.onOpen = onOpen;
        for (int i = 0; i < buttons.Length; i++)
        {
            int chest = i;
            buttons[i].onClick.AddListener(() => this.onOpen(chest));
        }
    }

    public void Show(ArenaPanel arena, int total, List<ArenaChestAPI> states, string rankText)
    {
        points.text = ArenaText.Points(total);
        rank.text = rankText;
        // the chests are not placed in proportion of their points: the bar fills from one to the next
        float width = ((RectTransform)fill.parent).rect.width;
        float filled = 0f;
        float from = 0f, fromPoints = 0f;
        for (int i = 0; i < chests.Length; i++)
        {
            bool known = i < states.Count;
            chests[i].transform.parent.gameObject.SetActive(known);
            if (!known) continue;
            ArenaChestAPI chest = states[i];
            chests[i].sprite = arena.Chest(chest.rarity, chest.IsOpened);
            chestPoints[i].text = UIBuilder.Number(chest.points);
            glows[i].enabled = chest.IsReady;
            buttons[i].interactable = chest.IsReady;

            RectTransform place = (RectTransform)chests[i].transform.parent;
            float to = Mathf.Clamp01(fill.parent.InverseTransformPoint(place.position).x / width + 0.5f);
            if (total >= chest.points) filled = to;
            else if (total > fromPoints) filled = Mathf.Lerp(from, to, (total - fromPoints) / (chest.points - fromPoints));
            from = to;
            fromPoints = chest.points;
        }
        fill.anchorMax = new Vector2(filled, 1f);
    }

    private void Update()
    {
        float size = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 4f);
        foreach (Image glow in glows) glow.rectTransform.localScale = Vector3.one * size;
    }
}
