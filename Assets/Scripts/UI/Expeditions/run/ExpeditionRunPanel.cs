using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// A floor of an expedition: the character walks to the chest, faster when the panel is touched. The walk lasts
/// the time the server said (Expedition.walkSeconds), whatever the screen: each touch hurries the character, up to
/// Expedition.maxBoost times faster, and it slows down again when the touches stop. The server refuses to open the
/// chest before the fastest player could have finished. What stands in
/// its way was decided by the server when the expedition was sent (Expedition.run): this panel only shows it.
///   - a barricade stops the character for a while, the time it takes to destroy it;
///   - a monster is fought: the fight is played as the server computed it, event after event;
///   - the chest may be kept by a guardian, a monster that leaves the chest when it dies;
///   - when the life of the character falls to zero, the expedition comes back at once.
/// The obstacles, the life bars and the texts of the fights are built by code: the prefab is not modified.
/// </summary>
public class ExpeditionRunPanel : MonoBehaviour
{
    public Expedition expedition;
    public Rigidbody2D rb;
    public bool endMiniGame = false;
    public GameObject crewViewport;
    public GameObject crewMemberPrefab;
    private GameObject crewMember;
    public GameObject expeditionRunPanel;
    // the finger of the prefab that told to touch the screen: it is not shown anymore
    public Image touchImage;
    public GameObject targetViewport;
    private GameObject Background;
    private Event target;
    public Event[] targetAvailableList;
    [Tooltip("Never shown: the font and the style of the texts of the fights")]
    public Text title;
    [Tooltip("The chests found so far, at the top left: the guardian of the floor and its name are on the right")]
    public Text lootNumberText;
    [Tooltip("The floor under way out of all the floors, next to the chests")]
    public Text floorText;
    public int size = ExpeditionGridPanel.SIZE_S;

    // what a touch adds to the speed of the character, and how fast it slows down again, per second
    private const float boostPerTouch = 0.5f;
    private const float boostDecay = 1f;
    // where the character starts and where it reaches the chest, in the coordinates of the panel
    private float startX;
    private float endX;
    // how far the character went, from the start of the floor (0) to its chest (1)
    private float progress;
    // how many times faster than without touching the character walks now, from 1 to Expedition.maxBoost
    private float boost = 1f;

    // the hop of the character at each step, the same as in the mine (Match3Panel.Walk): the pace, in radians per
    // second, and the height, as a part of the height of the character
    private const float hopPace = 7.2f;
    private const float hopHeight = 0.07f;
    // where the character is in its steps: 0 is a foot on the ground
    private float hopPhase;

    // how far from the center of the character an obstacle stands when it stops it, in the units of the panel
    private const float obstacleGap = 105f;
    // the center of the character is about this far from the center of the chest when it reaches it
    private const float chestGap = 66f;
    private const float fightSoundVolume = 0.5f;
    private static readonly Color damageColor = new Color(1f, 0.9f, 0.6f);
    private static readonly Color criticalColor = new Color(1f, 0.75f, 0.1f);
    private static readonly Color hurtColor = new Color(1f, 0.35f, 0.3f);
    private static readonly Color healColor = new Color(0.45f, 1f, 0.45f);
    private static readonly Color skillColor = new Color(0.6f, 0.85f, 1f);
    private static readonly Color poisonColor = new Color(0.7f, 1f, 0.3f);

    /// <summary>An obstacle of the floor that is not reached yet: where the character stops, and what is shown there.</summary>
    private class Obstacle
    {
        public EncounterAPI encounter;
        // the progress of the character when it stops there
        public float at;
        public EncounterView view;
    }

    private readonly List<Obstacle> obstacles = new List<Obstacle>();
    private EncounterAPI guardian;
    private EncounterView guardianView;
    private CanvasGroup chestGroup;
    // a floor whose chest holds nothing shows an empty chest one time in four; otherwise no chest is shown at all
    private const float emptyChestShown = 0.25f;
    private bool noChest;
    private RectTransform crewImage;
    private Slider healthBar;
    private Text healthText;
    private Image healthFill;
    // the green of the prefab: the color of the bar of a character in good health
    private Color healthyColor;
    private static readonly Color woundedColor = new Color(1f, 0.75f, 0.1f);
    private static readonly Color dyingColor = new Color(0.95f, 0.2f, 0.15f);
    // true while the character is stopped by a barricade or a fight
    private bool stopped;
    // true while the character falls from the floor above, at the start of the floor
    private bool landing;
    // the fall from the floor above at the start, the jump into the hole at the end: well under a second each
    private const float fallSeconds = 0.4f;
    private const float squashSeconds = 0.12f;
    private const float jumpSeconds = 0.3f;
    private const float sinkSeconds = 0.25f;
    // how long the chest stays open before the next floor: the fall that starts it is taken from it, so that a floor
    // lasts as long as before
    private const float chestSeconds = 1.5f;
    private static readonly Color holeColor = new Color(0.05f, 0.03f, 0.02f, 1f);
    private static readonly Color holeRimColor = new Color(0.35f, 0.22f, 0.12f, 1f);
    private static readonly Color dustColor = new Color(0.85f, 0.78f, 0.65f, 0.9f);

    /// <summary>A character meets an obstacle (barricade, monster or guardian), before it is destroyed or fought.</summary>
    public static event System.Action<ExpeditionRunPanel, EncounterAPI> EncounterMet;

    private void Start()
    {
        if (touchImage != null) touchImage.gameObject.SetActive(false);
        crewMember =Instantiate(crewMemberPrefab, crewViewport.transform);
        // the character leading the expedition is the one walking
        Transform crewImageTransform = crewMember.transform.Find("CrewImage");
        crewImage = crewImageTransform as RectTransform;
        if (crewImageTransform != null && expedition != null && expedition.character != null && expedition.character.graphics != null)
        {
            Image image = crewImageTransform.GetComponent<Image>();
            image.sprite = expedition.character.graphics;
            image.preserveAspect = true;
        }
        // the biome of an event is chosen in Maestro; that of a location of the story follows its level
        Biome biome = BackgroundDatabase.BiomeOf(expedition != null ? expedition.location : null);
        Background = Instantiate(BackgroundDatabase.instance.PickBackground(biome), this.transform);
        Background.transform.SetSiblingIndex(0);
        crewMember.transform.SetSiblingIndex(0);
        ClipCrew();
        lootNumberText.text = "0";

        target = EventManager.instance.GenerateRandomEvent(targetAvailableList, targetViewport);
        target.transform.position = targetViewport.transform.position;
        // the character is moved by the time, not by the physics: the walk lasts as long on every screen
        if (rb != null) rb.simulated = false;
        startX = CrewX();
        endX = PanelPosition(targetViewport.transform).x - chestGap;
        InitHealth();
        InitNoChest();
        InitEncounters();
        updateUI();
        StartCoroutine(Land());
    }

    private void Update()
    {
        if (endMiniGame) return;
        UpdateCrewPosition();
        if (stopped || landing) return;

        float walk = expedition != null ? Mathf.Max(0.1f, expedition.walkSeconds) : ExpeditionTimingAPI.DEFAULT_WALK_MS / 1000f;
        boost = Mathf.Max(1f, boost - boostDecay * Time.deltaTime);
        progress = Mathf.Min(1f, progress + Time.deltaTime * boost / walk);
        Hop(Time.deltaTime * boost);
        if (obstacles.Count > 0 && progress >= obstacles[0].at)
        {
            Obstacle obstacle = obstacles[0];
            obstacles.RemoveAt(0);
            progress = obstacle.at;
            PlaceCrew();
            StartCoroutine(Meet(obstacle.encounter, obstacle.view, false));
            return;
        }
        PlaceCrew();
        if (progress < 1f) return;
        if (guardian != null)
        {
            EncounterAPI met = guardian;
            guardian = null;
            StartCoroutine(Meet(met, guardianView, true));
        }
        else
        {
            ReachChest();
        }
    }

    /// <summary>Puts the character where its progress says, between the start of the floor and the chest.</summary>
    private void PlaceCrew()
    {
        RectTransform panel = (RectTransform)transform;
        float x = Mathf.Lerp(startX, endX, progress);
        // the reverse of PanelPosition: from the center of the panel to its pivot, then to the world
        float local = x - panel.rect.size.x * (panel.pivot.x - 0.5f);
        Vector3 position = crewViewport.transform.position;
        position.x = panel.TransformPoint(new Vector3(local, 0f, 0f)).x;
        crewViewport.transform.position = position;
        UpdateCrewPosition();
    }

    /// <summary>Hides the chest of a floor whose chest is empty, three times out of four.</summary>
    private void InitNoChest()
    {
        ExpeditionFloorAPI floor = expedition != null ? expedition.CurrentFloor : null;
        noChest = target is Chest && floor != null && string.IsNullOrEmpty(floor.chest) && Random.value >= emptyChestShown;
        if (!noChest) return;
        chestGroup = target.gameObject.GetComponent<CanvasGroup>();
        if (chestGroup == null) chestGroup = target.gameObject.AddComponent<CanvasGroup>();
        chestGroup.alpha = 0f;
    }

    /// <summary>The end of the floor: the chest opens, then the next floor starts.</summary>
    private void ReachChest()
    {
        Stop();
        if (noChest)
        {
            // nothing to open: the next floor starts at once
            expedition.floorsCompleted++;
            endMiniGame = true;
            ExpeditionFloorAPI last = expedition.CurrentFloor;
            if (last != null)
            {
                if (last.healed > 0) Float(CrewPosition() + new Vector2(0f, 60f), L.F("run.healed", last.healed), healColor, 34);
                SetHealth(last.hpEnd);
            }
            updateUI();
            StartCoroutine(WaitForEnding());
            return;
        }
        // the server tells what the chest of the floor holds: the best rarity of its items, or nothing
        if (target is Chest chest && expedition.CurrentFloor != null) chest.SetContent(expedition.CurrentFloor.chest);
        target.Reach();
        // a chest plays its own sound when it opens, by what it holds
        if (!(target is Chest)) ExpeditionFold.Play(Sfx.EventReach, 1f, 0.6f);
        expedition.floorsCompleted++;
        endMiniGame = true;
        ExpeditionFloorAPI floor = expedition.CurrentFloor;
        if (floor != null)
        {
            // what the character recovers at the end of a floor
            if (floor.healed > 0) Float(CrewPosition() + new Vector2(0f, 60f), L.F("run.healed", floor.healed), healColor, 34);
            SetHealth(floor.hpEnd);
        }
        updateUI();
        StartCoroutine(WaitForEnding());
    }

    private IEnumerator WaitForEnding()
    {
        // the chest opens, then a hole opens in front of the character, who jumps into it: the next floor starts
        // with its fall from above
        float exit = jumpSeconds + sinkSeconds + 0.15f;
        if (!noChest) yield return new WaitForSeconds(Mathf.Max(0.3f, chestSeconds - fallSeconds - exit));
        yield return JumpIntoHole();
        expedition.floorOver = true;
    }

    // ---- from a floor to the next

    /// <summary>
    /// The start of a floor: the character falls from the floor above (from the top of the panel, faster and
    /// faster), squashes as it lands in a little dust, then walks.
    /// </summary>
    private IEnumerator Land()
    {
        if (crewImage == null) yield break;
        landing = true;
        CanvasGroup group = CrewGroup();
        RectTransform panel = (RectTransform)transform;
        float height = Mathf.Max(200f, panel.rect.height * 0.5f - CrewPosition().y + crewImage.rect.height);
        for (float time = 0f; time < fallSeconds; time += Time.deltaTime)
        {
            float t = time / fallSeconds;
            // the gravity: the way left falls as the square of the time
            crewImage.anchoredPosition = new Vector2(0f, height * (1f - t * t));
            group.alpha = Mathf.Clamp01(t * 4f);
            yield return null;
        }
        crewImage.anchoredPosition = Vector2.zero;
        group.alpha = 1f;
        ExpeditionFold.Play(Sfx.Step, 1f, 0.5f);
        Dust();
        for (float time = 0f; time < squashSeconds; time += Time.deltaTime)
        {
            float t = Mathf.Sin(time / squashSeconds * Mathf.PI);
            crewImage.localScale = new Vector3(1f + 0.18f * t, 1f - 0.18f * t, 1f);
            yield return null;
        }
        crewImage.localScale = Vector3.one;
        landing = false;
    }

    /// <summary>
    /// The end of a floor: a hole opens in the ground in front of the character, who jumps into it and is gone,
    /// then the hole closes.
    /// </summary>
    private IEnumerator JumpIntoHole()
    {
        if (crewImage == null) yield break;
        CanvasGroup group = CrewGroup();
        float size = crewImage.rect.height;
        Vector2 hole = new Vector2(size * 0.55f, -size * 0.5f);
        RectTransform rim = HoleImage("Hole", hole, new Vector2(size * 0.75f, size * 0.16f), holeRimColor);
        RectTransform inside = HoleImage("HoleInside", hole + new Vector2(0f, -2f), new Vector2(size * 0.62f, size * 0.1f), holeColor);
        for (float time = 0f; time < 0.15f; time += Time.deltaTime)
        {
            float open = time / 0.15f;
            rim.localScale = inside.localScale = new Vector3(open, 1f, 1f);
            yield return null;
        }
        rim.localScale = inside.localScale = Vector3.one;
        // a short arc forward, up to the hole
        for (float time = 0f; time < jumpSeconds; time += Time.deltaTime)
        {
            float t = time / jumpSeconds;
            crewImage.anchoredPosition = new Vector2(hole.x * t, size * 0.35f * 4f * t * (1f - t));
            yield return null;
        }
        // down the hole: it sinks, shrinks and fades under the ground
        for (float time = 0f; time < sinkSeconds; time += Time.deltaTime)
        {
            float t = time / sinkSeconds;
            crewImage.anchoredPosition = new Vector2(hole.x, -size * 0.6f * t * t);
            crewImage.localScale = new Vector3(1f - 0.4f * t, 1f - 0.4f * t, 1f);
            group.alpha = 1f - t;
            yield return null;
        }
        group.alpha = 0f;
        ExpeditionFold.Play(Sfx.Step, 0.7f, 0.6f);
        for (float time = 0f; time < 0.15f; time += Time.deltaTime)
        {
            rim.localScale = inside.localScale = new Vector3(1f - time / 0.15f, 1f, 1f);
            yield return null;
        }
        Destroy(rim.gameObject);
        Destroy(inside.gameObject);
    }

    /// <summary>
    /// The character, its hole and its dust are only seen inside the panel: when it falls from above or down the
    /// hole, it does not show over the panels around. The rest of the panel (monsters, chest, texts) is not clipped.
    /// </summary>
    private void ClipCrew()
    {
        // the clip takes the place of crewViewport among its brothers (same order of drawing), over the whole panel
        Transform parent = crewViewport.transform.parent;
        RectTransform clip = UIBuilder.Child("CrewClip", parent, Vector2.zero, Vector2.one);
        clip.SetSiblingIndex(crewViewport.transform.GetSiblingIndex());
        clip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        clip.gameObject.AddComponent<RectMask2D>();
        if (parent != transform)
        {
            // the bounds of the panel, whatever the parent of crewViewport
            RectTransform panel = (RectTransform)transform;
            Vector3[] corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            clip.anchorMin = clip.anchorMax = new Vector2(0.5f, 0.5f);
            clip.position = (corners[0] + corners[2]) / 2f;
            clip.sizeDelta = new Vector2(panel.rect.width * panel.lossyScale.x, panel.rect.height * panel.lossyScale.y)
                / clip.lossyScale.x;
        }
        // the character keeps its place on the screen: it is still moved with crewViewport (PlaceCrew)
        crewViewport.transform.SetParent(clip, true);
    }

    /// <summary>The fade of the character, without touching the color of its image (grey when it dies).</summary>
    private CanvasGroup CrewGroup()
    {
        CanvasGroup group = crewImage.GetComponent<CanvasGroup>();
        if (group == null) group = crewImage.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        return group;
    }

    /// <summary>A dark flat oval of the hole, on the ground next to the character, below it.</summary>
    private RectTransform HoleImage(string name, Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<RectTransform>();
        rect.SetParent(crewImage.parent, false);
        rect.SetSiblingIndex(crewImage.GetSiblingIndex());
        rect.GetComponent<LayoutElement>().ignoreLayout = true;
        rect.anchorMin = rect.anchorMax = crewImage.anchorMin;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = crewImage.anchoredPosition + position;
        rect.sizeDelta = size;
        rect.localScale = new Vector3(0f, 1f, 1f);
        Image image = rect.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    /// <summary>A few pixels of dust thrown sideways when the character lands.</summary>
    private void Dust()
    {
        float size = crewImage.rect.height;
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            RectTransform speck = HoleImage("Dust", new Vector2(side * size * 0.2f, -size * 0.45f), new Vector2(8f, 8f), dustColor);
            speck.localScale = Vector3.one;
            StartCoroutine(Fly(speck, new Vector2(side * Random.Range(30f, 70f), Random.Range(5f, 30f))));
        }
    }

    private IEnumerator Fly(RectTransform speck, Vector2 way)
    {
        Vector2 from = speck.anchoredPosition;
        Image image = speck.GetComponent<Image>();
        for (float time = 0f; time < 0.35f; time += Time.deltaTime)
        {
            float t = time / 0.35f;
            speck.anchoredPosition = from + way * Mathf.Sqrt(t);
            image.color = new Color(dustColor.r, dustColor.g, dustColor.b, dustColor.a * (1f - t));
            yield return null;
        }
        Destroy(speck.gameObject);
    }


    public void UpdateCrewPosition()
    {
        crewMember.transform.position = crewViewport.transform.position;
    }

    public void updateUI()
    {
        lootNumberText.text = expedition.LootFound().ToString();
        floorText.text = expedition.currentFloor + "/" + expedition.nbTtotalFloor;
    }

    public void Touch()
    {
        // touching does not hurry a barricade or a fight
        if (endMiniGame || stopped || landing) return;
        ExpeditionFold.Play(Sfx.Step, 1f, 0.7f);
        float max = expedition != null ? Mathf.Max(1f, expedition.maxBoost) : ExpeditionTimingAPI.DEFAULT_MAX_BOOST;
        boost = Mathf.Min(max, boost + boostPerTouch);
    }

    public void SetExpedition(Expedition expedition)
    {
        this.expedition = expedition;
        updateUI();
    }

    // ---- obstacles and fights

    /// <summary>The life bar of the walking character: hidden when the server sent no fight.</summary>
    private void InitHealth()
    {
        healthBar = crewMember.GetComponentInChildren<Slider>(true);
        if (healthBar == null) return;
        healthText = healthBar.GetComponentInChildren<Text>(true);
        if (healthText == null) healthText = crewMember.GetComponentsInChildren<Text>(true).FirstOrDefault();
        if (expedition == null || expedition.run == null || expedition.maxHp <= 0)
        {
            healthBar.gameObject.SetActive(false);
            if (healthText != null) healthText.gameObject.SetActive(false);
            return;
        }
        if (healthBar.fillRect != null) healthFill = healthBar.fillRect.GetComponent<Image>();
        if (healthFill != null) healthyColor = healthFill.color;
        // the bar only shows the life: it must not take the touches that hurry the character
        healthBar.interactable = false;
        healthBar.transition = Selectable.Transition.None;
        healthBar.wholeNumbers = false;
        healthBar.minValue = 0;
        healthBar.maxValue = expedition.maxHp;
        SetHealth(expedition.hp);
    }

    private void SetHealth(int hp)
    {
        expedition.hp = Mathf.Clamp(hp, 0, Mathf.Max(1, expedition.maxHp));
        if (healthBar != null) healthBar.value = expedition.hp;
        if (healthFill != null)
        {
            // green above half of the life, then turning orange, then red when a quarter is left
            float left = expedition.hp / (float)Mathf.Max(1, expedition.maxHp);
            healthFill.color = left >= 0.5f ? Color.Lerp(woundedColor, healthyColor, (left - 0.5f) * 4f)
                : Color.Lerp(dyingColor, woundedColor, (left - 0.25f) * 4f);
        }
        if (healthText != null) healthText.text = expedition.hp + "/" + expedition.maxHp;
    }

    /// <summary>Places what the server planned on this floor: the obstacles on the way, the guardian on the chest.</summary>
    private void InitEncounters()
    {
        ExpeditionFloorAPI floor = expedition != null ? expedition.CurrentFloor : null;
        if (floor == null || floor.encounters == null) return;

        float characterHeight = crewImage != null ? crewImage.rect.height : 128f;
        float groundY = CrewPosition().y - characterHeight * 0.5f;
        foreach (EncounterAPI encounter in floor.encounters.OrderBy(e => e.position))
        {
            string kind = encounter.IsBarricade || encounter.monster == null ? MonsterArt.BARRICADE : encounter.monster.kind;
            float height = characterHeight * MonsterArt.Scale(kind);
            if (encounter.IsGuardian || encounter.position >= 100)
            {
                // one guardian a floor: it hides the chest it keeps
                if (guardian != null) continue;
                guardian = encounter;
                chestGroup = target.gameObject.GetComponent<CanvasGroup>();
                if (chestGroup == null) chestGroup = target.gameObject.AddComponent<CanvasGroup>();
                chestGroup.alpha = 0f;
                guardianView = EncounterView.Create(targetViewport.transform, new Vector2(0f, -10f),
                    Mathf.Min(height * 1.1f, characterHeight * 1.18f), encounter, title);
                continue;
            }
            // the server counts the same positions to know how long the expedition takes (ExpeditionTiming)
            float at = Mathf.Clamp(encounter.position, 5, 95) / 100f;
            float stopX = Mathf.Lerp(startX, endX, at);
            float y = groundY + height * 0.5f;
            EncounterView view = EncounterView.Create(transform, new Vector2(stopX + obstacleGap, y), height, encounter, title);
            // above the background, below the character
            view.transform.SetSiblingIndex(1);
            obstacles.Add(new Obstacle { encounter = encounter, at = at, view = view });
        }
    }

    /// <summary>The character is stopped by a barricade or a monster, then walks again, unless it died.</summary>
    private IEnumerator Meet(EncounterAPI encounter, EncounterView view, bool keepsChest)
    {
        Stop();
        // the tutorial may pause the game here to explain the obstacle
        EncounterMet?.Invoke(this, encounter);
        // at least a frame, then as long as Marius explains the obstacle
        do yield return null;
        while (TutorialManager.HoldsEncounter);
        bool alive = true;
        if (encounter.IsBarricade || encounter.fight == null)
        {
            yield return BreakBarricade(encounter, view);
        }
        else
        {
            yield return Fight(encounter, view);
            alive = encounter.fight.win;
        }

        if (!alive)
        {
            yield return Die();
            yield break;
        }
        if (keepsChest)
        {
            // the guardian is dead: its chest appears, unless it holds nothing and is not shown
            for (float time = 0f; !noChest && time < 0.3f; time += Time.deltaTime)
            {
                if (chestGroup != null) chestGroup.alpha = time / 0.3f;
                yield return null;
            }
            if (chestGroup != null && !noChest) chestGroup.alpha = 1f;
            stopped = false;
            ReachChest();
            yield break;
        }
        Walk();
    }

    /// <summary>The character hits the barricade for as long as the server said, then the barricade breaks.</summary>
    private IEnumerator BreakBarricade(EncounterAPI encounter, EncounterView view)
    {
        float duration = Mathf.Max(0.5f, encounter.duration / 1000f);
        // the blows follow the speed of the character, when it is known
        float blow = expedition.character != null && expedition.character.combat != null
            ? Mathf.Clamp(expedition.character.combat.interval / 1000f, 0.3f, 2f) : 0.8f;
        float nextBlow = blow / 2f;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            if (view != null) view.SetHp(encounter.hp * (1f - time / duration));
            if (time >= nextBlow)
            {
                nextBlow += blow;
                Lunge();
                if (view != null) view.Shake();
                ExpeditionFold.Play(Sfx.Hit, 0.8f, fightSoundVolume);
            }
            yield return null;
        }
        ExpeditionFold.Play(Sfx.BarricadeBreak, 1f, 0.7f);
        if (view != null) yield return view.Vanish();
    }

    /// <summary>Plays a fight as the server computed it: each event is shown at its time.</summary>
    private IEnumerator Fight(EncounterAPI encounter, EncounterView view)
    {
        FightAPI fight = encounter.fight;
        List<FightEventAPI> events = fight.events ?? new List<FightEventAPI>();
        SetHealth(fight.hpStart);
        int next = 0;
        float duration = fight.duration / 1000f;
        for (float time = 0f; time < duration || next < events.Count; time += Time.deltaTime)
        {
            while (next < events.Count && events[next].t <= time * 1000f)
            {
                Show(events[next], view);
                next++;
            }
            yield return null;
        }

        if (fight.win)
        {
            SetHealth(fight.hpEnd);
            ExpeditionFold.Play(Sfx.MonsterDown, 1f, 0.7f);
            if (view != null) yield return view.Vanish();
        }
        else
        {
            SetHealth(0);
        }
    }

    private void Show(FightEventAPI e, EncounterView view)
    {
        Vector2 crew = CrewPosition() + new Vector2(0f, 50f);
        Vector2 monster = view != null ? PanelPosition(view.transform) + new Vector2(0f, 40f) : crew + new Vector2(obstacleGap, 0f);
        // several events of the same moment do not hide each other
        Vector2 spread = new Vector2(Random.Range(-25f, 25f), Random.Range(-12f, 12f));
        bool named = !string.IsNullOrEmpty(e.skill) && e.skill != "thorns" && e.skill != "dodge"
            && !(e.skill == "poison" && e.type == FightEventAPI.HIT)
            && !(e.skill == "last_stand" && e.type == FightEventAPI.DODGE)
            && !((e.skill == "drain" || e.skill == "healing_aura") && e.type == FightEventAPI.HEAL);

        switch (e.type)
        {
            case FightEventAPI.HIT:
                if (e.ByCharacter)
                {
                    bool indirect = e.skill == "poison" || e.skill == "thorns";
                    if (!indirect) Lunge();
                    if (view != null) view.Shake(e.crit ? 16f : 8f);
                    Float(monster + spread, "-" + e.amount + (e.crit ? " !" : ""),
                        e.skill == "poison" ? poisonColor : e.crit ? criticalColor : damageColor, e.crit ? 44 : 34);
                    ExpeditionFold.Play(e.crit ? Sfx.CriticalHit : Sfx.Hit, indirect ? 1.4f : 1f, fightSoundVolume);
                }
                else
                {
                    if (view != null) view.Lunge();
                    if (crewImage != null) StartCoroutine(EncounterView.Punch(crewImage, new Vector2(-8f, 0f), 0.15f));
                    Float(crew + spread, "-" + e.amount, hurtColor, 34);
                    ExpeditionFold.Play(Sfx.Hurt, 1f, fightSoundVolume);
                }
                break;
            case FightEventAPI.HEAL:
                if (e.amount > 0) Float(crew + spread, "+" + e.amount, healColor, 34);
                break;
            case FightEventAPI.DODGE:
                if (view != null) view.Lunge();
                Float(crew + spread, e.skill == "last_stand" ? L.T("run.untouchable") : L.T("run.dodge"), skillColor, 30);
                break;
        }
        if (named)
        {
            Float(crew + new Vector2(0f, 45f), Equipment.SkillName(e.skill), skillColor, 30);
            ExpeditionFold.Play(Sfx.SkillUse, 1f, fightSoundVolume);
        }
        SetHealth(e.hp);
        if (view != null) view.SetHp(e.monsterHp);
    }

    /// <summary>The character died: the expedition is over, and comes back with what was found before.</summary>
    private IEnumerator Die()
    {
        endMiniGame = true;
        expedition.failed = true;
        SetHealth(0);
        SoundManager.Play(Sfx.Defeat);
        Float(CrewPosition() + new Vector2(0f, 60f), "K.O.", hurtColor, 54);
        if (crewImage != null)
        {
            // the character falls on its back
            for (float time = 0f; time < 0.4f; time += Time.deltaTime)
            {
                crewImage.localRotation = Quaternion.Euler(0f, 0f, 90f * time / 0.4f);
                yield return null;
            }
            crewImage.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Image image = crewImage.GetComponent<Image>();
            if (image != null) image.color = new Color(0.6f, 0.6f, 0.6f);
        }
        yield return new WaitForSeconds(1.6f);
        expedition.floorOver = true;
    }

    private void Stop()
    {
        stopped = true;
        // back on the ground: the blows and the jump into the hole start from there
        hopPhase = 0f;
        if (crewImage != null) crewImage.anchoredPosition = Vector2.zero;
    }

    /// <summary>The character hops at each step, faster when it is hurried; its life bar does not move.</summary>
    private void Hop(float walkedSeconds)
    {
        if (crewImage == null) return;
        hopPhase = Mathf.Repeat(hopPhase + walkedSeconds * hopPace, Mathf.PI);
        crewImage.anchoredPosition = new Vector2(0f, Mathf.Sin(hopPhase) * crewImage.rect.height * hopHeight);
    }

    private void Walk()
    {
        stopped = false;
    }

    /// <summary>The character strikes: its image jumps forward.</summary>
    private void Lunge()
    {
        if (crewImage != null) StartCoroutine(EncounterView.Punch(crewImage, new Vector2(18f, 0f), 0.15f));
    }

    private void Float(Vector2 position, string content, Color color, int size)
    {
        EncounterView.FloatText(transform, position, title, content, color, size);
    }

    /// <summary>The position of a transform in this panel, from the center of the panel.</summary>
    private Vector2 PanelPosition(Transform other)
    {
        RectTransform panel = (RectTransform)transform;
        Vector2 local = panel.InverseTransformPoint(other.position);
        // InverseTransformPoint counts from the pivot of the panel
        return local + Vector2.Scale(panel.rect.size, panel.pivot - new Vector2(0.5f, 0.5f));
    }

    private Vector2 CrewPosition()
    {
        return PanelPosition(crewViewport.transform);
    }

    private float CrewX()
    {
        return CrewPosition().x;
    }
}
