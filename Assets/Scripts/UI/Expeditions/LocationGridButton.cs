using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Newtonsoft.Json;

/// <summary>
/// A case of the map of the story (SendExpeditionPanel). Touching it adds it to the cases chosen, or takes it out, when
/// it is revealed and no expedition explores it; its number tells its place among them. The scout button of the panel
/// then digs them (Dig), which tells their rarity, once per expedition. Under the fog of war a case is greyed and cannot be chosen.
/// </summary>
public class LocationGridButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    /// <summary>The least share of its loot a case keeps (engine.story.min-loot-percent): its vein is then worked out.</summary>
    public const int VeinFloor = 20;
    public int caseId;
    public GameObject pickaxePrefab;
    public GameObject border;
    public GameObject digCostText;
    public int digCost = 0;
    public float digTime = 0.2f;
    /// <summary>Scouted: its rarity is known until an expedition is sent there.</summary>
    private bool isClicked = false;

    /// <summary>What the map tells of the case; null until the map is read.</summary>
    public StoryCaseAPI State { get; private set; }
    public bool IsVillage { get; private set; }
    public bool IsScouted => isClicked;
    public bool CanBeSent => State != null && State.revealed && !State.exploring;

    /// <summary>Its place among the cases chosen, from 1; 0: not chosen.</summary>
    public int Place { get; private set; }
    public bool IsSelected => Place > 0;

    private Image fog;
    private Text info;
    // its place among the cases chosen: the object SelectionNumber of the prefab
    private RectTransform number;

    private void Awake()
    {
        Coins.Write(digCostText.GetComponent<Text>(), "-\u00a0" + Coins.Amount(digCost));
        digCostText.SetActive(false);
    }

    private void OnDisable()
    {
        // never leave a cost label showing when the button goes away or the panel closes
        if (digCostText != null) digCostText.SetActive(false);
    }

    /// <summary>Shows the case as the map tells it: its fog, its rarity once scouted, its passes and its loot.</summary>
    public void ShowCase(StoryCaseAPI state, bool village)
    {
        State = state;
        IsVillage = village;
        if (fog == null)
        {
            fog = UIBuilder.Image(UIBuilder.Child("Fog", transform, Vector2.zero, Vector2.one), null,
                StoryMapStyle.Fog, false);
            info = UIBuilder.Text(UIBuilder.Child("Info", transform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f)),
                UIBuilder.ModelText, "", 22, TextAnchor.MiddleCenter);
            info.color = StoryMapStyle.Ink;
            StoryMapStyle.Halo(info);
            // the border of the selection stays above the fog and the texts
            if (border != null) border.transform.SetAsLastSibling();
            NumberBadge().SetAsLastSibling();
        }
        bool revealed = state != null && state.revealed;
        // a case seen under its fog, revealed since (the map was read again): its fog lifts, as on the reveal screen
        bool lifting = revealed && fog.gameObject.activeSelf && hiddenBefore && isActiveAndEnabled;
        hiddenBefore = !revealed && state != null;
        if (lifting) StartCoroutine(LiftFog());
        else if (!(liftRoutine && revealed))
        {
            if (liftRoutine) StopAllFog();
            fog.gameObject.SetActive(!revealed);
        }

        // an expedition under way there: the icon of the expeditions, set in the prefab (the text without it);
        // what is left of the case is told under the map, when it is chosen (SendExpeditionPanel.ShowCaseInfo)
        bool exploring = revealed && state.exploring;
        Transform icon = transform.Find("ExploringIcon");
        if (icon != null) icon.gameObject.SetActive(exploring);
        info.text = exploring && icon == null ? L.T("story.exploring") : "";

        // a case worked out, its vein run down to the floor (the bar of the strip under the map is full): the green
        // check of its bottom right corner, set in the prefab
        Transform done = transform.Find("CompletedMark");
        if (done != null) done.gameObject.SetActive(state != null && state.IsFinished);

        isClicked = revealed && state.rarity.HasValue;
        Tint(isClicked ? state.rarity.Value : -1);
    }

    private bool hiddenBefore;
    private bool liftRoutine;

    private IEnumerator LiftFog()
    {
        liftRoutine = true;
        List<Image> fogs = new List<Image> { fog };
        float elapsed = 0f;
        while (elapsed < StoryRevealOverlay.FogTime && liftRoutine)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            StoryRevealOverlay.Lift(fogs, Mathf.Clamp01(elapsed / StoryRevealOverlay.FogTime));
            yield return null;
        }
        if (liftRoutine) StopAllFog();
    }

    /// <summary>The fog back as it was, hidden: it is shown again by ShowCase when needed.</summary>
    private void StopAllFog()
    {
        liftRoutine = false;
        fog.color = StoryMapStyle.Fog;
        fog.rectTransform.localScale = Vector3.one;
        fog.gameObject.SetActive(false);
    }

    public void ClickLocation()
    {
        SendExpeditionPanel panel = SendExpeditionPanel.instance;
        if (panel.isDiging || ExpeditionManager.instance.isSending) return;
        if (State == null || !State.revealed || panel.Locked)
        {
            SoundManager.Play(Sfx.Error);
            return;
        }
        if (State.exploring)
        {
            MessagePanel.instance.DisplayMessage(L.T("story.busy.title"), L.T("story.busy"));
            return;
        }
        panel.TouchCase(this);
    }

    /// <summary>
    /// Shows the case as chosen, with its red border and its place (from 1), or as not chosen (0). The panel keeps the
    /// cases chosen (SendExpeditionPanel.TouchCase).
    /// </summary>
    /// <param name="numbered">false: the border alone, as in the tutorial where a single case is chosen</param>
    public void ShowSelected(int place, bool numbered = true)
    {
        Place = place;
        border.GetComponent<Image>().color = IsSelected ? Color.red : Color.black;
        border.SetActive(IsSelected);
        RectTransform badge = NumberBadge();
        badge.gameObject.SetActive(IsSelected && numbered);
        Text label = badge.GetComponentInChildren<Text>(true);
        if (label != null) label.text = place.ToString();
    }

    /// <summary>The number of the prefab, at the top left corner of the case; built by code when it has not got it.</summary>
    private RectTransform NumberBadge()
    {
        if (number != null) return number;
        number = transform.Find("SelectionNumber") as RectTransform;
        if (number == null)
        {
            number = UIBuilder.Child("SelectionNumber", transform, new Vector2(0.04f, 0.56f), new Vector2(0.44f, 0.96f));
            UIBuilder.Image(number, null, new Color(0.75f, 0.1f, 0.1f, 1f), false);
            UIBuilder.Text(UIBuilder.Child("Text", number, Vector2.zero, Vector2.one), UIBuilder.ModelText, "", 40,
                TextAnchor.MiddleCenter).color = Color.white;
            number.gameObject.SetActive(false);
        }
        return number;
    }

    /// <summary>
    /// Sends a scout to the case: the dig of before, at the same price, which tells its rarity. onDone gets whether
    /// the scout came back with it. Run by the panel, one case after the other (SendExpeditionPanel.Scouting), on an
    /// object that stays active: the case may be gone when the server answers.
    /// </summary>
    public IEnumerator Dig(Action<bool> onDone)
    {
        digCostText.SetActive(false);
        SoundManager.Play(Sfx.Dig);
        GameObject Pickaxe = Instantiate(pickaxePrefab, this.transform);
        Pickaxe.transform.position = this.transform.position + new Vector3(25, 85, 0);

        float start = Time.time;
        long status = 0;
        string response = null;
        DigCaseRequest body = new DigCaseRequest { location = SendExpeditionPanel.instance.location.name, caseId = caseId, cost = digCost };
        yield return NetworkManager.Instance.PostJson(NetworkManager.digCaseEndPoint, body, (code, text) =>
        {
            status = code;
            response = text;
        });
        // the animation lasts at least digTime, however fast the API answers
        float remaining = digTime - (Time.time - start);
        if (remaining > 0)
        {
            yield return new WaitForSeconds(remaining);
        }
        if (Pickaxe != null) Destroy(Pickaxe);

        if (status == 200)
        {
            DigCaseResponse dug = JsonConvert.DeserializeObject<DigCaseResponse>(response);
            Inventory.Instance.CurrentMoney = dug.money;
            if (this == null)
            {
                // the panel was closed meanwhile: the map read when it opens again tells what was found
                onDone?.Invoke(true);
                yield break;
            }
            isClicked = true;
            if (State != null) State.rarity = dug.rarity;
            //affichage du résultat
            Tint(dug.rarity);
            // the better the case, the higher the sound
            if (dug.rarity > 0) SoundManager.Play(Sfx.DigFound, 1f + 0.12f * (dug.rarity - 1));
            else SoundManager.Play(Sfx.DigNothing);
            onDone?.Invoke(true);
            yield break;
        }

        if (status == 402)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.no_money.title"), L.T("dig.error.money"));
        }
        else if (status == 409 && StoryErrors.IsCaseBusy(response))
        {
            MessagePanel.instance.DisplayMessage(L.T("story.busy.title"), L.T("story.busy"));
            SendExpeditionPanel.instance.LoadMap();
        }
        else if (status == 409)
        {
            MessagePanel.instance.DisplayMessage(L.T("error.nobody.title"), L.T("error.nobody"));
            CharacterManager.Instance.Refresh(ok => { if (ok) ExpeditionManager.instance.RecoverLostExpeditions(); });
        }
        else if (status == 403 && StoryErrors.IsClosed(response))
        {
            MessagePanel.instance.DisplayMessage(L.T("story.locked.title"), SendExpeditionPanel.instance.LockedText());
            SendExpeditionPanel.instance.LoadMap();
        }
        else if (status == 403)
        {
            MessagePanel.instance.DisplayMessage(L.T("story.hidden.title"), L.T("story.hidden"));
            SendExpeditionPanel.instance.LoadMap();
        }
        else
        {
            MessagePanel.instance.DisplayMessage(L.T("error.title"), L.T("dig.error.failed") + "\n" + response);
        }
        onDone?.Invoke(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (State != null && State.revealed) border.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!IsSelected)
        {
            border.SetActive(false);
        }
        digCostText.SetActive(false);
    }

    /// <summary>The case takes the color of the rarity its scout found; -1: none, the white of the map.</summary>
    private void Tint(int rarity)
    {
        var image = GetComponent<Image>();
        Color color = rarity < 0 ? Color.white : RarityColor((EventLocationType)rarity, Color.white);
        color.a = rarity < 0 ? 0f : 0.35f;
        image.color = color;
    }

    public static Color RarityColor(EventLocationType rarity, Color noRarity)
    {
        switch (rarity)
        {
            case EventLocationType.UpToOneBonus: return Color.green;
            case EventLocationType.UpToTwoBonus: return Color.blue;
            case EventLocationType.UpToThreeBonus: return Color.magenta;
            case EventLocationType.UpTofourBonus: return Color.red;
            default: return noRarity;
        }
    }
}

/// <summary>The colors of the map of the story, white for now (the map will be drawn later).</summary>
public static class StoryMapStyle
{
    public static readonly Color Paper = new Color(1f, 1f, 1f, 1f);
    public static readonly Color Grid = new Color(0.75f, 0.75f, 0.75f, 1f);
    public static readonly Color Fog = new Color(0.32f, 0.34f, 0.40f, 0.95f);
    public static readonly Color Ink = new Color(0.15f, 0.12f, 0.10f, 1f);
    public static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

    /// <summary>A light halo around a text of the map, so that it reads on the drawing as on the white map.</summary>
    public static void Halo(Text text)
    {
        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.97f, 0.88f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    /// <summary>
    /// The drawing of the map of a region, that is of a location (Resources/Sprites/StoryMaps/&lt;region&gt;, e.g.
    /// mordak); null: none, the map is white.
    /// </summary>
    public static Sprite Background(string region)
    {
        if (string.IsNullOrEmpty(region)) return null;
        return Resources.Load<Sprite>("Sprites/StoryMaps/" + region.ToLowerInvariant());
    }
}

/// <summary>
/// The refusals of the story, told apart by the text of the API: it relays only the status and the message of the
/// engine.
/// </summary>
public static class StoryErrors
{
    public static bool IsCaseBusy(string response) => Has(response, "exploring the case");
    public static bool IsHidden(string response) => Has(response, "not revealed");
    /// <summary>The location is still locked (403, see SendExpeditionPanel.Locked).</summary>
    public static bool IsClosed(string response) => Has(response, "not available yet");
    public static bool IsMapMissing(string response) => Has(response, "Treasure map not found");
    public static bool NeedsCase(string response) => Has(response, "needs a case");

    private static bool Has(string response, string text)
    {
        return response != null && response.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
