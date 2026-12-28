using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What a step gives, in a row: an icon and a number for each thing. The model is laid out in the prefab.</summary>
public class JournalGifts : MonoBehaviour
{
    [Tooltip("Copied for each thing given: an Image \"Icon\" and a Text \"Count\"")]
    public RectTransform model;

    public void Show(JournalRewardAPI reward)
    {
        ArenaPanel.Clear(model);
        foreach (JournalTexts.Gift gift in JournalTexts.Gifts(reward))
        {
            RectTransform line = ArenaPanel.Copy(model);
            line.Find("Icon").GetComponent<Image>().sprite = gift.icon;
            line.Find("Count").GetComponent<Text>().text = UIBuilder.Number(gift.count);
        }
    }
}
