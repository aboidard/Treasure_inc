using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The thin bar above the expeditions under way: the heads of the characters who are away, the chests found so far and an
/// arrow. A touch folds all the expeditions, or unfolds them; the choice is kept on the device. Sending an expedition or a
/// raid unfolds them too.
/// <para>
/// Everything is laid out in the scene (object "ExpeditionFoldBar" of the canvas), at the place it has once the expeditions
/// are folded; the code moves it above the highest one otherwise, and fills it. Folded expeditions are only transparent
/// (CanvasGroup of the grid) and go on exactly as before.
/// </para>
/// </summary>
public class ExpeditionFold : MonoBehaviour
{
    private const string FoldedPref = "expeditions.folded";
    private const float slideSeconds = 0.18f;

    private static ExpeditionFold instance;

    [Tooltip("The bar itself, hidden while nobody is away")]
    public RectTransform bar;
    [Tooltip("Of the grid of the expeditions")]
    public CanvasGroup expeditions;
    [Tooltip("The places of the grid, any order")]
    public RectTransform[] places;
    [Tooltip("Between the bar and the highest expedition")]
    public float gap = 8f;
    [Tooltip("The parent of the heads, with a layout; its first child is the model")]
    public RectTransform heads;
    public Text chestCount;
    public Image arrow;

    private bool folded;
    private float slide;
    private Vector2 home;
    private Sprite up;
    private Sprite down;
    private int shownChests = -1;
    private readonly List<Image> headImages = new List<Image>();
    private static readonly Vector3[] corners = new Vector3[4];

    /// <summary>True while the expeditions are not seen: they are silent. Marius shows one in his tutorial.</summary>
    public static bool IsFolded => instance != null && instance.folded && !IsShowing;

    /// <summary>Marius may be showing an expedition: they are all unfolded meanwhile.</summary>
    private static bool IsShowing => TutorialManager.IsRunning || JournalGuide.IsRunning;

    /// <summary>A sound of an expedition under way: not heard while the expeditions are folded.</summary>
    public static void Play(Sfx sfx, float pitch = 1f, float volume = 1f)
    {
        if (!IsFolded) SoundManager.Play(sfx, pitch, volume);
    }

    private void Awake()
    {
        instance = this;
        folded = PlayerPrefs.GetInt(FoldedPref, 0) == 1;
        slide = IsFolded ? 1f : 0f;
        home = bar.anchoredPosition;
        up = UIBuilder.PixelSprite("...#...", "..###..", ".#####.", "#######");
        down = UIBuilder.PixelSprite("#######", ".#####.", "..###..", "...#...");
        headImages.Add(heads.GetChild(0).GetComponent<Image>());
        bar.GetComponent<Button>().onClick.AddListener(Toggle);
        bar.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Toggle()
    {
        // the tutorial shows its expedition
        if (IsShowing) return;
        SetFolded(!folded);
        SoundManager.Play(folded ? Sfx.PanelClose : Sfx.PanelOpen);
    }

    /// <summary>An expedition or a raid just left: they are all unfolded, as if the player had touched the bar.</summary>
    public static void Unfold()
    {
        if (instance != null && instance.folded) instance.SetFolded(false);
    }

    private void SetFolded(bool value)
    {
        folded = value;
        PlayerPrefs.SetInt(FoldedPref, folded ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void LateUpdate()
    {
        bool hide = IsFolded;
        slide = Mathf.MoveTowards(slide, hide ? 1f : 0f, Time.unscaledDeltaTime / slideSeconds);
        expeditions.alpha = 1f - slide;
        expeditions.blocksRaycasts = !hide;
        expeditions.interactable = !hide;

        List<Expedition> away = ExpeditionManager.instance != null ? ExpeditionManager.instance.expeditionList : null;
        bool shown = away != null && away.Count > 0;
        if (bar.gameObject.activeSelf != shown) bar.gameObject.SetActive(shown);
        if (!shown) return;
        Fill(away);
        Place();
    }

    private void Fill(List<Expedition> away)
    {
        int chests = 0;
        int count = 0;
        for (int i = 0; i < away.Count; i++)
        {
            Expedition expedition = away[i];
            if (expedition == null) continue;
            if (expedition.nbTtotalFloor > 0) chests += expedition.LootFound();
            if (expedition.party != null && expedition.party.Count > 0)
            {
                for (int j = 0; j < expedition.party.Count; j++) ShowHead(count++, expedition.party[j]);
            }
            else if (expedition.character != null) ShowHead(count++, expedition.character);
        }
        for (int i = count; i < headImages.Count; i++)
        {
            if (headImages[i].gameObject.activeSelf) headImages[i].gameObject.SetActive(false);
        }
        if (chests != shownChests)
        {
            shownChests = chests;
            chestCount.text = chests.ToString();
        }
        Sprite direction = IsFolded ? up : down;
        if (arrow.sprite != direction) arrow.sprite = direction;
    }

    private void ShowHead(int index, GameCharacter character)
    {
        if (index == headImages.Count) headImages.Add(Instantiate(headImages[0], heads));
        Image head = headImages[index];
        Sprite bust = character != null ? CharacterArt.Bust(character.graphics) : null;
        if (head.sprite != bust) head.sprite = bust;
        bool known = bust != null;
        if (head.gameObject.activeSelf != known) head.gameObject.SetActive(known);
    }

    /// <summary>Above the highest place that is taken; at its place in the scene once the expeditions are folded.</summary>
    private void Place()
    {
        // read at each frame: the canvas may have changed since
        bar.anchoredPosition = home;
        Vector3 rest = bar.localPosition;
        float top = rest.y;
        foreach (RectTransform place in places)
        {
            if (place.childCount == 0) continue;
            place.GetWorldCorners(corners);
            float edge = bar.parent.InverseTransformPoint(corners[1]).y + gap + bar.rect.height * bar.pivot.y;
            top = Mathf.Max(top, edge);
        }
        bar.localPosition = new Vector3(rest.x, Mathf.Lerp(top, rest.y, slide), rest.z);
    }
}
