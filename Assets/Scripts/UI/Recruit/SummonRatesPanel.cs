using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The characters of a portal and their chances: a window over the recruitment, laid out in the prefab
/// Resources/Prefabs/SummonRatesPanel (the places, and the model of a line); the code fills it. Every chance comes from the
/// server.
/// </summary>
public class SummonRatesPanel : Panel
{
    private const string Prefab = "Prefabs/SummonRatesPanel";

    public static SummonRatesPanel instance;

    public Text title;
    public Text portalName;
    [Tooltip("The chance of each rank")]
    public Text ranks;
    public ScrollRect list;
    public SummonRateRow rowModel;

    private PortalAPI portal;

    /// <summary>Puts the panel of the prefab next to the crew panel, waiting out of the screen like the others.</summary>
    public static SummonRatesPanel Create(GameObject crewPanel)
    {
        SummonRatesPanel model = Resources.Load<SummonRatesPanel>(Prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Prefab + " not found : no chances");
            return null;
        }
        Transform source = crewPanel.transform;
        SummonRatesPanel created = Instantiate(model, source.parent, false);
        created.name = model.name;
        created.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
        return created;
    }

    public static void Open(PortalAPI portal)
    {
        if (instance == null || portal == null || instance.IsOpen()) return;
        instance.portal = portal;
        instance.Show();
    }

    /// <summary>A chance as the player reads it: "0,125 %".</summary>
    public static string Percent(double percent) => L.Decimal(percent, "0.###") + " %";

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    protected override void WillStart()
    {
        title.text = L.T("recruit.rates");
        rowModel.gameObject.SetActive(false);
    }

    protected override void WillShow()
    {
        list.verticalNormalizedPosition = 1f;
        portalName.text = L.Admin(portal.name, portal.nameEn, portal.namePt);
        ranks.text = string.Join("   ", (portal.rates ?? new List<RankRateAPI>())
            // never cut between a rank and its chance
            .Select(rate => (CharacterRank.Colored(rate.rank) + " " + Percent(rate.percent)).Replace(' ', '\u00a0')
                .Replace("<color\u00a0", "<color ")));

        Transform rows = rowModel.transform.parent;
        for (int i = rows.childCount - 1; i >= 0; i--)
        {
            GameObject row = rows.GetChild(i).gameObject;
            if (row == rowModel.gameObject) continue;
            // destroyed at the end of the frame: hidden until then, so the layout forgets it at once
            row.SetActive(false);
            Destroy(row);
        }
        // the strongest first, and the rarest first in a rank
        foreach (CharacterAPI character in (portal.characters ?? new List<CharacterAPI>())
            .OrderByDescending(c => CharacterRank.Tier(c.rank)).ThenBy(c => c.rate).ThenBy(c => c.num))
        {
            Instantiate(rowModel, rows, false).Fill(character);
        }
    }
}
