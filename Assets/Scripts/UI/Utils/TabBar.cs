using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A row of tabs, one of them open (see InventoryTabs and ForgePanel). Everything is laid out in the scene or in a
/// prefab; the code only writes the counts, and shows which tab is open.
/// </summary>
public class TabBar : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public Image icon;
        public Text count;
    }

    public Tab[] tabs;
    [Header("The other tabs than the open one; their pictures come from the skin")]
    [Range(0f, 1f)] public float closedIconAlpha = 0.65f;
    [Tooltip("The tab open at first, from 0")]
    public int firstTab;

    /// <summary>Raised when the player touches another tab than the open one.</summary>
    public event Action<int> Opened;

    private int? index;
    /// <summary>The open tab, from 0; kept from one opening of the panel to the next.</summary>
    public int Index => index ?? First;

    protected virtual int First => firstTab;

    protected virtual void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int tab = i;
            tabs[i].button.onClick.AddListener(() => Open(tab));
        }
        ShowOpen();
    }

    public void SetCount(int tab, int count)
    {
        tabs[tab].count.text = UIBuilder.Number(count);
    }

    protected virtual void Open(int tab)
    {
        if (tab == Index) return;
        index = tab;
        ShowOpen();
        Opened?.Invoke(tab);
    }

    private void ShowOpen()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool open = i == Index;
            SkinImage.Set(tabs[i].button.GetComponent<Image>(), open ? SkinSprite.Button : SkinSprite.TabClosed);
            foreach (Text text in tabs[i].button.GetComponentsInChildren<Text>(true))
            {
                SkinText.Set(text, open ? SkinColor.TextOnTabOpen : SkinColor.TextOnTabClosed);
            }
            tabs[i].icon.color = new Color(1f, 1f, 1f, open ? 1f : closedIconAlpha);
        }
    }
}
