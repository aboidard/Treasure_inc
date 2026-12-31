using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The fight of a raid (see Expedition.raid): the party against a boss, in a cave of the mine. It takes two places of
/// the grid of the expeditions, one above the other: a mark is left in each, and the panel covers both.
///   - the characters walk in from the left of the screen to their places, staggered on the left;
///   - the boss waits on the right; every few blows it charges a big one (its club raised, glowing red) that hits the
///     whole party; below a share of its life it gets angry;
///   - some bosses shut themselves in a shell, then come out dazed, stars turning over their head;
///   - the fight was played by the server when the party left: the panel only shows its events, at their time.
/// Everything is built by code: no scene nor prefab holds it.
/// </summary>
public class RaidPanel : MonoBehaviour
{
    /// <summary>The name of the mark left in a place of the grid taken by a raid.</summary>
    public const string RESERVED = "RaidReserved";

    public Expedition expedition;
    public bool endMiniGame;

    private const float fightSoundVolume = 0.5f;
    private const float deathPause = 1.6f;
    /// <summary>How long the victory shows, once the boss is gone.</summary>
    private const float victoryPause = 1f;
    private static readonly Color caveColor = new Color(0.1f, 0.08f, 0.07f, 1f);
    private static readonly Color barBackColor = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color bossBarColor = new Color(0.85f, 0.2f, 0.2f);
    private static readonly Color heroBarColor = new Color(0.3f, 0.85f, 0.35f);
    private static readonly Color woundedColor = new Color(1f, 0.75f, 0.1f);
    private static readonly Color dyingColor = new Color(0.95f, 0.2f, 0.15f);
    private static readonly Color damageColor = new Color(1f, 0.9f, 0.6f);
    private static readonly Color criticalColor = new Color(1f, 0.75f, 0.1f);
    private static readonly Color hurtColor = new Color(1f, 0.35f, 0.3f);
    private static readonly Color healColor = new Color(0.45f, 1f, 0.45f);
    private static readonly Color skillColor = new Color(0.6f, 0.85f, 1f);
    private static readonly Color poisonColor = new Color(0.7f, 1f, 0.3f);
    private static readonly Color chargeColor = new Color(1f, 0.35f, 0.25f);
    private static readonly Color rageColor = new Color(1f, 0.62f, 0.58f);
    private static readonly Color downColor = new Color(0.55f, 0.55f, 0.55f);
    private static readonly Color fetterColor = new Color(0.55f, 0.65f, 1f);
    private static readonly Color shellColor = new Color(0.75f, 0.78f, 0.82f);
    private static readonly Color starColor = new Color(1f, 0.88f, 0.3f);
    private static readonly Color coinColor = new Color(1f, 0.78f, 0.2f);
    /// <summary>How long the boss takes to go in or out of its shell.</summary>
    private const float hidingSeconds = 0.25f;
    private const int starCount = 3;
    private const int coinsDropped = 4;

    /// <summary>A character of the party: where it stands, its look, its life.</summary>
    private class Hero
    {
        public GameCharacter character;
        public RectTransform root;
        public RectTransform body;
        public Image image;
        public RectTransform fill;
        public Image fillImage;
        public Text hpText;
        public int maxHp;
        public int hp;
        public bool down;
        /// <summary>Until when (Time.time) it is fettered by the boss.</summary>
        public float fetteredUntil;
        public GameObject chains;
    }

    private readonly List<Hero> heroes = new List<Hero>();
    private RectTransform rect;
    private RectTransform arena;
    private RectTransform bossRoot;
    private RectTransform bossBody;
    private Image bossImage;
    private RectTransform bossFill;
    private Text bossHpText;
    private CanvasGroup bossGroup;
    private Text model;
    private RaidAPI raid;
    private string bossKind;
    private int bossMaxHp;
    private bool raging;
    private bool charging;
    // the time of the last big blow: the hits of that moment are its own, on each character
    private int smashAt = -1;
    private Coroutine bossPose;
    // in its shell: no other pose shows until it comes out
    private bool shut;
    /// <summary>Until when (Time.time) the boss is dazed, out of its shell.</summary>
    private float dazedUntil;
    private GameObject stars;
    private static Sprite starSprite;
    private static Sprite coinSprite;
    private GameObject top;
    private GameObject bottom;
    private readonly List<GameObject> marks = new List<GameObject>();

    /// <summary>
    /// Builds the panel of a raid over two places of the grid of the expeditions, the first one above the second.
    /// </summary>
    public static RaidPanel Create(Expedition expedition, GameObject top, GameObject bottom)
    {
        Transform grid = top.transform.parent;
        RectTransform rect = UIBuilder.Child("RaidPanel", grid, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
        // the layout of the grid places its places, not this panel: it follows them by itself
        rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        rect.SetAsLastSibling();
        RaidPanel panel = rect.gameObject.AddComponent<RaidPanel>();
        panel.expedition = expedition;
        panel.top = top;
        panel.bottom = bottom;
        panel.Reserve(top);
        panel.Reserve(bottom);
        panel.rect = rect;
        panel.Follow();
        panel.Build();
        return panel;
    }

    /// <summary>Leaves a mark in a place of the grid: it is no longer free for another expedition.</summary>
    private void Reserve(GameObject place)
    {
        RectTransform mark = UIBuilder.Child(RESERVED, place.transform, Vector2.zero, Vector2.one);
        marks.Add(mark.gameObject);
    }

    private void OnDestroy()
    {
        // the places of the grid are free again
        foreach (GameObject mark in marks)
        {
            if (mark != null) Destroy(mark);
        }
    }

    private void LateUpdate()
    {
        Follow();
    }

    /// <summary>Covers the two places of the grid, wherever its layout put them.</summary>
    private void Follow()
    {
        if (top == null || bottom == null || rect == null) return;
        RectTransform parent = (RectTransform)rect.parent;
        RectTransform topRect = (RectTransform)top.transform;
        RectTransform bottomRect = (RectTransform)bottom.transform;
        Vector3[] corners = new Vector3[4];
        topRect.GetWorldCorners(corners);
        Vector2 topLeft = parent.InverseTransformPoint(corners[1]);
        bottomRect.GetWorldCorners(corners);
        Vector2 bottomRight = parent.InverseTransformPoint(corners[3]);
        // the anchors on the pivot of the grid: the local points count from there
        rect.anchorMin = parent.pivot;
        rect.anchorMax = parent.pivot;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = (topLeft + bottomRight) / 2f;
        rect.sizeDelta = new Vector2(Mathf.Abs(bottomRight.x - topLeft.x), Mathf.Abs(topLeft.y - bottomRight.y));
    }

    // ---- building

    private void Build()
    {
        model = UIBuilder.ModelText;
        raid = expedition.raid;
        bossKind = raid != null && raid.boss != null ? raid.boss.kind : null;
        bossMaxHp = raid != null && raid.boss != null ? Mathf.Max(1, raid.boss.hp) : 1;

        // it stops the touches: the hideout is behind
        UIBuilder.Panel(rect, true);
        arena = UIBuilder.Child("Arena", rect, Vector2.zero, Vector2.one);
        arena.offsetMin = new Vector2(10f, 10f);
        arena.offsetMax = new Vector2(-10f, -10f);
        UIBuilder.Image(arena, null, caveColor, false);
        arena.gameObject.AddComponent<RectMask2D>();
        // the arena shakes with the big blows: what stays still is in a child
        RectTransform stage = UIBuilder.Child("Stage", arena, Vector2.zero, Vector2.one);
        BuildCave(stage);
        arena = stage;

        BuildBoss();
        BuildParty();
        StartCoroutine(Play());
    }

    /// <summary>The cave of the raids: the prefab of the database of the scene (Prefabs/LevelBackdround/raid).</summary>
    private void BuildCave(RectTransform stage)
    {
        GameObject cave = BackgroundDatabase.instance != null ? BackgroundDatabase.instance.raid : null;
        if (cave == null) return;
        GameObject instance = Instantiate(cave, stage, false);
        RectTransform caveRect = instance.GetComponent<RectTransform>();
        caveRect.anchorMin = Vector2.zero;
        caveRect.anchorMax = Vector2.one;
        caveRect.offsetMin = Vector2.zero;
        caveRect.offsetMax = Vector2.zero;
    }

    private void BuildBoss()
    {
        bossRoot = UIBuilder.Child("Boss", arena, new Vector2(0.74f, 0.08f), new Vector2(0f, 0f), Vector2.zero);
        float height = Mathf.Max(120f, (rect.sizeDelta.y - 20f) * 0.72f);
        bossRoot.sizeDelta = new Vector2(height, height);
        bossRoot.pivot = new Vector2(0.5f, 0f);
        bossGroup = bossRoot.gameObject.AddComponent<CanvasGroup>();
        bossGroup.blocksRaycasts = false;
        bossBody = UIBuilder.Child("Body", bossRoot, Vector2.zero, Vector2.one);
        bossImage = UIBuilder.Image(bossBody, BossArt.Frame(bossKind, BossArt.IDLE), Color.white, false);
        bossImage.preserveAspect = true;
        // the party stands on the left: the boss looks at it
        if (BossArt.FacesRight(bossKind)) bossBody.localScale = new Vector3(-1f, 1f, 1f);

        // its name and its life, at the top right
        RectTransform bar = UIBuilder.Child("BossBar", rect, new Vector2(0.5f, 1f), new Vector2(0.97f, 1f));
        bar.offsetMin = new Vector2(0f, -68f);
        bar.offsetMax = new Vector2(0f, -38f);
        UIBuilder.Image(bar, null, barBackColor, false);
        bossFill = UIBuilder.Child("Fill", bar, Vector2.zero, Vector2.one);
        UIBuilder.Image(bossFill, null, bossBarColor, false);
        bossHpText = UIBuilder.Text(UIBuilder.Child("Hp", bar, Vector2.zero, Vector2.one), model, "", 22, TextAnchor.MiddleCenter);
        bossHpText.color = Color.white;
        RectTransform nameRect = UIBuilder.Child("BossName", rect, new Vector2(0.5f, 1f), new Vector2(0.97f, 1f));
        nameRect.offsetMin = new Vector2(0f, -38f);
        nameRect.offsetMax = new Vector2(0f, -12f);
        Text name = UIBuilder.Text(nameRect, model, BossName(), 24, TextAnchor.LowerRight);
        name.color = new Color(1f, 0.85f, 0.6f);
        Outline outline = name.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        SetBossHp(bossMaxHp);
    }

    /// <summary>The name of the boss in the language of the game; the one sent by the engine when unknown.</summary>
    private string BossName()
    {
        string sent = raid != null && raid.boss != null ? raid.boss.name : "";
        return string.IsNullOrEmpty(bossKind) ? sent : L.T("boss." + bossKind, sent);
    }

    /// <summary>The characters, staggered on the left of the arena from the top: they come in from outside.</summary>
    private void BuildParty()
    {
        List<GameCharacter> party = expedition.party ?? new List<GameCharacter>();
        int count = Mathf.Max(1, party.Count);
        float arenaHeight = Mathf.Max(1f, rect.sizeDelta.y - 20f);
        // a bigger party is shown smaller, so that its characters do not hide each other
        float size = Mathf.Min(arenaHeight * 0.22f, arenaHeight * 0.62f / count + 20f);
        for (int i = 0; i < party.Count; i++)
        {
            GameCharacter character = party[i];
            float y = count == 1 ? 0.5f : Mathf.Lerp(0.74f, 0.2f, i / (float)(count - 1));
            // one step further on the right every other character, as in a line of battle
            float x = 0.15f + (i % 2 == 1 ? 0.08f : 0f);
            Hero hero = new Hero { character = character };
            hero.root = UIBuilder.Child("Hero" + i, arena, new Vector2(x, y), Vector2.zero, new Vector2(size, size));
            hero.body = UIBuilder.Child("Body", hero.root, Vector2.zero, Vector2.one);
            hero.image = UIBuilder.Image(hero.body, character != null ? character.graphics : null, Color.white, false);
            hero.image.preserveAspect = true;

            RectTransform bar = UIBuilder.Child("Bar", hero.root, new Vector2(0.05f, -0.14f), new Vector2(0.95f, -0.04f));
            UIBuilder.Image(bar, null, barBackColor, false);
            hero.fill = UIBuilder.Child("Fill", bar, Vector2.zero, Vector2.one);
            hero.fillImage = UIBuilder.Image(hero.fill, null, heroBarColor, false);
            hero.hpText = UIBuilder.Text(UIBuilder.Child("Hp", hero.root, new Vector2(-0.3f, -0.3f), new Vector2(1.3f, -0.14f)),
                model, "", 20, TextAnchor.UpperCenter);
            hero.hpText.color = Color.white;
            hero.hpText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);

            RaidHeroAPI sent = raid != null && raid.party != null && i < raid.party.Count ? raid.party[i] : null;
            hero.maxHp = sent != null ? Mathf.Max(1, sent.maxHp) : 1;
            SetHp(hero, hero.maxHp);
            heroes.Add(hero);
        }
    }

    // ---- the fight

    private IEnumerator Play()
    {
        float intro = expedition.raidIntroSeconds;
        // shown again after a restart: the fight goes on where it would be
        float start = raid != null ? Mathf.Max(0f, expedition.raidElapsedSeconds - intro) : 0f;
        if (start <= 0f) yield return Intro(intro);
        if (raid == null)
        {
            // nothing to show (an older server): the party comes back
            yield return End(false);
            yield break;
        }

        List<RaidEventAPI> events = raid.events ?? new List<RaidEventAPI>();
        int next = 0;
        float duration = raid.duration / 1000f;
        while (next < events.Count && events[next].t < start * 1000f)
        {
            Skip(events[next], start * 1000f);
            next++;
        }
        for (float time = start; time < duration || next < events.Count; time += Time.deltaTime)
        {
            while (next < events.Count && events[next].t <= time * 1000f)
            {
                Show(events[next]);
                next++;
            }
            yield return null;
        }
        yield return End(raid.win);
    }

    /// <summary>The party walks in from the left of the screen; the boss appears in its corner.</summary>
    private IEnumerator Intro(float duration)
    {
        duration = Mathf.Max(0.5f, duration);
        float start = -(rect.sizeDelta.x * 0.3f + 150f);
        foreach (Hero hero in heroes) hero.root.anchoredPosition = new Vector2(start, 0f);
        bossGroup.alpha = 0f;
        ExpeditionFold.Play(Sfx.Step, 0.8f, 0.7f);
        float walk = duration * 0.75f;
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            for (int i = 0; i < heroes.Count; i++)
            {
                // one after the other, each one a little later
                float delay = walk * 0.25f * i / Mathf.Max(1, heroes.Count);
                float life = Mathf.Clamp01((time - delay) / (walk * 0.75f));
                float eased = 1f - (1f - life) * (1f - life);
                float hop = Mathf.Abs(Mathf.Sin(life * Mathf.PI * 5f)) * 10f * (1f - life);
                heroes[i].root.anchoredPosition = new Vector2(Mathf.Lerp(start, 0f, eased), hop);
            }
            bossGroup.alpha = Mathf.Clamp01((time - duration * 0.3f) / (duration * 0.4f));
            yield return null;
        }
        foreach (Hero hero in heroes) hero.root.anchoredPosition = Vector2.zero;
        bossGroup.alpha = 1f;
        Float(new Vector2(0f, 20f), L.T("raid.fight"), criticalColor, 56);
        ExpeditionFold.Play(Sfx.EventReach, 0.8f, 0.8f);
    }

    /// <summary>
    /// An event that happened while the game was closed: only what is left of it shows, at this time of the fight (ms).
    /// </summary>
    private void Skip(RaidEventAPI e, float now)
    {
        Hero hero = e.hero.HasValue && e.hero.Value >= 0 && e.hero.Value < heroes.Count ? heroes[e.hero.Value] : null;
        if (hero != null && e.hp.HasValue) SetHp(hero, e.hp.Value);
        if (hero != null && e.type == RaidEventAPI.DOWN)
        {
            hero.down = true;
            SetHp(hero, 0);
            hero.body.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hero.image.color = downColor;
        }
        if (e.type == RaidEventAPI.RAGE)
        {
            raging = true;
            bossImage.color = rageColor;
        }
        if (e.type == RaidEventAPI.SHELL)
        {
            shut = true;
            SetPose(BossArt.SHUT);
        }
        if (e.type == RaidEventAPI.UNSHELL)
        {
            shut = false;
            SetPose(BossArt.IDLE);
            float left = (e.t + e.amount - now) / 1000f;
            if (left > 0f) StartCoroutine(Daze(left));
        }
        SetBossHp(e.bossHp);
    }

    private void Show(RaidEventAPI e)
    {
        Hero hero = e.hero.HasValue && e.hero.Value >= 0 && e.hero.Value < heroes.Count ? heroes[e.hero.Value] : null;
        Vector2 spread = new Vector2(Random.Range(-25f, 25f), Random.Range(-12f, 12f));
        Vector2 at = hero != null ? HeroPosition(hero) + new Vector2(0f, 40f) : BossPosition();
        bool named = !string.IsNullOrEmpty(e.skill) && e.skill != "thorns" && e.skill != "dodge"
            && !(e.skill == "poison" && e.type == RaidEventAPI.HIT)
            && !(e.skill == "last_stand" && e.type == RaidEventAPI.DODGE)
            && !((e.skill == "drain" || e.skill == "healing_aura") && e.type == RaidEventAPI.HEAL);

        switch (e.type)
        {
            case RaidEventAPI.HIT:
                if (e.ByCharacter)
                {
                    bool indirect = e.skill == "poison" || e.skill == "thorns";
                    if (hero != null && !indirect) Punch(hero.body, new Vector2(22f, 0f), 0.15f);
                    if (shut)
                    {
                        // the hits bounce on its shell
                        Punch(bossBody, new Vector2(4f, 0f), 0.1f);
                        Float(BossPosition() + spread, "-" + e.amount, shellColor, 26);
                        ExpeditionFold.Play(Sfx.Hit, 1.7f, fightSoundVolume * 0.6f);
                        break;
                    }
                    Punch(bossBody, new Vector2(e.crit ? 16f : 8f, 0f), 0.15f);
                    if (e.crit) Hurt();
                    Float(BossPosition() + spread, "-" + e.amount + (e.crit ? " !" : ""),
                        e.skill == "poison" ? poisonColor : e.crit ? criticalColor : damageColor, e.crit ? 44 : 34);
                    ExpeditionFold.Play(e.crit ? Sfx.CriticalHit : Sfx.Hit, indirect ? 1.4f : 1f, fightSoundVolume);
                }
                else
                {
                    // a big blow already moved the boss: its hits on each character only show
                    bool smashed = e.t == smashAt;
                    if (!smashed) Strike(false);
                    if (hero != null) Punch(hero.body, new Vector2(smashed ? -24f : -10f, 0f), 0.15f);
                    Float(at + spread, "-" + e.amount, hurtColor, smashed ? 40 : 34);
                    ExpeditionFold.Play(Sfx.Hurt, 1f, fightSoundVolume);
                }
                break;
            case RaidEventAPI.HEAL:
                if (e.amount > 0) Float(at + spread, "+" + e.amount, healColor, 34);
                break;
            case RaidEventAPI.DODGE:
                // the character escaped a blow of the boss
                if (e.t != smashAt) Strike(false);
                Float(at + spread, e.skill == "last_stand" ? L.T("run.untouchable") : L.T("run.dodge"), skillColor, 30);
                break;
            case RaidEventAPI.CHARGE:
                StartCoroutine(Charge(expedition.raid != null && expedition.raid.boss != null ? expedition.raid.boss.chargeMs / 1000f : 1.5f));
                break;
            case RaidEventAPI.SMASH:
                charging = false;
                smashAt = e.t;
                Strike(true);
                Float(BossPosition() + new Vector2(-60f, 60f), L.T("raid.smash"), chargeColor, 48);
                ExpeditionFold.Play(Sfx.CriticalHit, 0.6f, 0.9f);
                Punch(arena, new Vector2(0f, -14f), 0.3f);
                break;
            case RaidEventAPI.RAGE:
                raging = true;
                bossImage.color = rageColor;
                Float(BossPosition() + new Vector2(0f, 90f), L.T("raid.rage"), chargeColor, 56);
                ExpeditionFold.Play(Sfx.SkillUse, 0.5f, 0.9f);
                Punch(bossRoot, new Vector2(0f, 20f), 0.3f);
                break;
            case RaidEventAPI.FETTER:
                if (hero != null) StartCoroutine(Fetter(hero, Mathf.Max(0.5f, e.amount / 1000f)));
                break;
            case RaidEventAPI.SHELL:
                ShutIn();
                break;
            case RaidEventAPI.UNSHELL:
                ComeOut(e.amount / 1000f);
                break;
            case RaidEventAPI.DOWN:
                if (hero != null) StartCoroutine(Fall(hero));
                break;
        }
        if (named && hero != null)
        {
            Float(HeroPosition(hero) + new Vector2(0f, 95f), Equipment.SkillName(e.skill), skillColor, 28);
            ExpeditionFold.Play(Sfx.SkillUse, 1f, fightSoundVolume);
        }
        if (hero != null && e.hp.HasValue) SetHp(hero, e.hp.Value);
        SetBossHp(e.bossHp);
    }

    /// <summary>The boss raises its club and glows, until the big blow falls (or for as long as it charges).</summary>
    private IEnumerator Charge(float duration)
    {
        charging = true;
        SetPose(BossArt.WINDUP);
        Float(BossPosition() + new Vector2(0f, 110f), "!", chargeColor, 64);
        Float(BossPosition() + new Vector2(-40f, 40f), L.T("raid.charge"), chargeColor, 30);
        ExpeditionFold.Play(Sfx.SkillUse, 0.6f, 0.7f);
        Color rest = raging ? rageColor : Color.white;
        float limit = Mathf.Max(0.3f, duration) + 0.5f;
        for (float time = 0f; charging && time < limit; time += Time.deltaTime)
        {
            float glow = 0.5f + 0.5f * Mathf.Sin(time * 18f);
            bossImage.color = Color.Lerp(rest, chargeColor, glow);
            bossBody.localScale = new Vector3(bossBody.localScale.x > 0 ? 1f : -1f, 1f, 1f) * (1f + 0.04f * glow);
            bossBody.anchoredPosition = new Vector2(Random.Range(-2f, 2f), 0f);
            yield return null;
        }
        charging = false;
        bossImage.color = raging ? rageColor : Color.white;
        bossBody.localScale = new Vector3(bossBody.localScale.x > 0 ? 1f : -1f, 1f, 1f);
        bossBody.anchoredPosition = Vector2.zero;
    }

    /// <summary>The boss strikes: its blow, then it recovers and stands again.</summary>
    private void Strike(bool big)
    {
        if (bossPose != null) StopCoroutine(bossPose);
        bossPose = StartCoroutine(StrikePose(big));
        Punch(bossBody, new Vector2(big ? -50f : -28f, 0f), big ? 0.3f : 0.2f);
    }

    private IEnumerator StrikePose(bool big)
    {
        SetPose(BossArt.STRIKE);
        yield return new WaitForSeconds(big ? 0.35f : 0.18f);
        yield return new WaitForSeconds(big ? 0.3f : 0.1f);
        if (!charging) SetPose(RestPose);
        bossPose = null;
    }

    /// <summary>The boss takes a critical hit: it shows hurt for a moment.</summary>
    private void Hurt()
    {
        if (BossArt.DropsCoins(bossKind)) StartCoroutine(DropCoins());
        if (charging || shut) return;
        if (bossPose != null) StopCoroutine(bossPose);
        bossPose = StartCoroutine(HurtPose());
    }

    private IEnumerator HurtPose()
    {
        SetPose(BossArt.HURT);
        yield return new WaitForSeconds(0.35f);
        if (!charging) SetPose(RestPose);
        bossPose = null;
    }

    /// <summary>What the boss looks like when it does nothing.</summary>
    private int RestPose => shut ? BossArt.SHUT : BossArt.IDLE;

    /// <summary>The boss shuts itself in its shell, whatever it was doing, until it comes out.</summary>
    private void ShutIn()
    {
        shut = true;
        charging = false;
        if (bossPose != null) StopCoroutine(bossPose);
        bossPose = StartCoroutine(HidingPose());
        Float(BossPosition() + new Vector2(0f, 80f), L.T("raid.shell"), shellColor, 40);
        ExpeditionFold.Play(Sfx.PanelClose, 0.6f, 0.9f);
    }

    /// <summary>The boss comes out of its shell, dazed for this long.</summary>
    private void ComeOut(float dazedSeconds)
    {
        shut = false;
        if (bossPose != null) StopCoroutine(bossPose);
        bossPose = StartCoroutine(HidingPose());
        Float(BossPosition() + new Vector2(0f, 90f), L.T("raid.dazed"), starColor, 48);
        ExpeditionFold.Play(Sfx.PanelOpen, 0.7f, 0.9f);
        if (dazedSeconds > 0f) StartCoroutine(Daze(dazedSeconds));
    }

    /// <summary>Half in its shell for a moment, then shut in it or standing out of it.</summary>
    private IEnumerator HidingPose()
    {
        SetPose(BossArt.HIDING);
        yield return new WaitForSeconds(hidingSeconds);
        SetPose(RestPose);
        if (shut) Punch(bossRoot, new Vector2(0f, -8f), 0.15f);
        bossPose = null;
    }

    /// <summary>The boss is dazed: it sways and stars turn over its head, for as long as the server said.</summary>
    private IEnumerator Daze(float duration)
    {
        dazedUntil = Time.time + duration;
        if (stars == null) stars = BuildStars();
        stars.SetActive(true);
        RectTransform ring = (RectTransform)stars.transform;
        while (Time.time < dazedUntil && !shut && !endMiniGame)
        {
            float turn = Time.time * 5f;
            for (int i = 0; i < ring.childCount; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / ring.childCount;
                RectTransform star = (RectTransform)ring.GetChild(i);
                star.anchoredPosition = new Vector2(Mathf.Cos(angle) * ring.sizeDelta.x * 0.5f, Mathf.Sin(angle) * ring.sizeDelta.y * 0.5f);
                // those behind its head look further
                star.localScale = Vector3.one * (1f - 0.25f * Mathf.Sin(angle));
            }
            bossBody.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 7f) * 4f);
            yield return null;
        }
        StopDaze();
    }

    private void StopDaze()
    {
        if (stars != null) stars.SetActive(false);
        bossBody.localRotation = Quaternion.identity;
    }

    private GameObject BuildStars()
    {
        if (starSprite == null)
        {
            starSprite = UIBuilder.PixelSprite(
                "....#....",
                "....#....",
                "...###...",
                "#########",
                ".#######.",
                "..#####..",
                "..#####..",
                ".###.###.",
                ".#.....#.");
        }
        float size = bossRoot.sizeDelta.x;
        RectTransform ring = UIBuilder.Child("Stars", bossRoot, new Vector2(0.5f, 0.9f), Vector2.zero, new Vector2(size * 0.55f, size * 0.12f));
        for (int i = 0; i < starCount; i++)
        {
            RectTransform star = UIBuilder.Child("Star" + i, ring, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.12f, size * 0.12f));
            UIBuilder.Image(star, starSprite, starColor, false);
        }
        return ring.gameObject;
    }

    /// <summary>A few coins jump out of the chest of the boss and fall at its feet.</summary>
    private IEnumerator DropCoins()
    {
        if (coinSprite == null) coinSprite = UIBuilder.PixelSprite(".###.", "##.##", "##.##", "##.##", ".###.");
        float size = bossRoot.sizeDelta.x;
        List<RectTransform> coins = new List<RectTransform>();
        List<Vector2> speeds = new List<Vector2>();
        for (int i = 0; i < coinsDropped; i++)
        {
            RectTransform coin = UIBuilder.Child("Coin", bossRoot, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(size * 0.05f, size * 0.05f));
            UIBuilder.Image(coin, coinSprite, coinColor, false);
            coins.Add(coin);
            speeds.Add(new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(0.7f, 1.2f)) * size);
        }
        const float life = 0.8f;
        for (float time = 0f; time < life; time += Time.deltaTime)
        {
            for (int i = 0; i < coins.Count; i++)
            {
                Vector2 at = speeds[i] * time + new Vector2(0f, -2f * size * time * time);
                // they stop on the ground
                coins[i].anchoredPosition = new Vector2(at.x, Mathf.Max(at.y, -0.5f * size));
            }
            yield return null;
        }
        foreach (RectTransform coin in coins) if (coin != null) Destroy(coin.gameObject);
    }

    private void SetPose(int frame)
    {
        Sprite sprite = BossArt.Frame(bossKind, frame);
        if (sprite != null) bossImage.sprite = sprite;
    }

    /// <summary>
    /// The boss fetters a character: chains hold it, bluish, for as long as the server said; it does not attack
    /// meanwhile (the server already left its blows out).
    /// </summary>
    private IEnumerator Fetter(Hero hero, float duration)
    {
        Punch(bossBody, new Vector2(-18f, 0f), 0.2f);
        Float(HeroPosition(hero) + new Vector2(0f, 70f), L.T("raid.fetter"), fetterColor, 34);
        ExpeditionFold.Play(Sfx.SkillUse, 0.8f, 0.8f);
        hero.fetteredUntil = Time.time + duration;
        if (hero.chains == null)
        {
            // two crossed chains over the character, made of a dark band with light links
            RectTransform chains = UIBuilder.Child("Chains", hero.root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(hero.root.sizeDelta.x * 1.1f, hero.root.sizeDelta.y * 0.12f));
            UIBuilder.Image(chains, null, new Color(0.25f, 0.28f, 0.35f, 0.9f), false);
            chains.localRotation = Quaternion.Euler(0f, 0f, 25f);
            RectTransform other = UIBuilder.Child("Chain", chains, new Vector2(0.5f, 0.5f), Vector2.zero, chains.sizeDelta);
            UIBuilder.Image(other, null, new Color(0.25f, 0.28f, 0.35f, 0.9f), false);
            other.localRotation = Quaternion.Euler(0f, 0f, -50f);
            hero.chains = chains.gameObject;
        }
        hero.chains.SetActive(true);
        while (Time.time < hero.fetteredUntil && !hero.down && !endMiniGame)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            hero.image.color = Color.Lerp(Color.white, fetterColor, 0.6f + 0.4f * pulse);
            yield return null;
        }
        if (hero.chains != null) hero.chains.SetActive(false);
        if (!hero.down) hero.image.color = Color.white;
    }

    /// <summary>A character fell: it lies on its back, grey, out of the fight.</summary>
    private IEnumerator Fall(Hero hero)
    {
        if (hero.down) yield break;
        hero.down = true;
        SetHp(hero, 0);
        Float(HeroPosition(hero) + new Vector2(0f, 60f), "K.O.", hurtColor, 44);
        ExpeditionFold.Play(Sfx.Hurt, 0.6f, 0.8f);
        for (float time = 0f; time < 0.4f; time += Time.deltaTime)
        {
            hero.body.localRotation = Quaternion.Euler(0f, 0f, 90f * time / 0.4f);
            yield return null;
        }
        hero.body.localRotation = Quaternion.Euler(0f, 0f, 90f);
        hero.image.color = downColor;
    }

    /// <summary>The end of the fight: the boss falls, or the party does; then the expedition comes back.</summary>
    private IEnumerator End(bool win)
    {
        endMiniGame = true;
        charging = false;
        expedition.failed = !win;
        if (win)
        {
            expedition.floorsCompleted = expedition.nbTtotalFloor;
            SetBossHp(0);
            ExpeditionFold.Play(Sfx.MonsterDown, 0.7f, 0.9f);
            // the fight is over only once the boss is nothing but dust
            yield return CrumbleBoss();
            Float(new Vector2(0f, 40f), L.T("raid.victory"), criticalColor, 64);
            for (float time = 0f; time < victoryPause; time += Time.deltaTime)
            {
                foreach (Hero hero in heroes)
                {
                    if (!hero.down) hero.body.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(time * 12f)) * 18f);
                }
                yield return null;
            }
            foreach (Hero hero in heroes) if (!hero.down) hero.body.anchoredPosition = Vector2.zero;
        }
        else
        {
            SoundManager.Play(Sfx.Defeat);
            Float(new Vector2(0f, 40f), L.T("raid.defeat"), hurtColor, 64);
            // the characters still standing when the time ran out flee
            foreach (Hero hero in heroes) if (!hero.down) StartCoroutine(Flee(hero));
            yield return new WaitForSeconds(deathPause);
        }
        expedition.floorOver = true;
    }

    /// <summary>
    /// The beaten boss crumbles to dust like the monsters of the mine, only slower (the settings are on the
    /// ExpeditionManager of the scene).
    /// </summary>
    private IEnumerator CrumbleBoss()
    {
        ExpeditionManager settings = ExpeditionManager.instance;
        // whatever it was doing, it stops there, hurt
        if (bossPose != null) StopCoroutine(bossPose);
        bossPose = null;
        shut = false;
        StopDaze();
        SetPose(BossArt.HURT);
        bossImage.color = raging ? rageColor : Color.white;
        bossBody.localScale = new Vector3(bossBody.localScale.x > 0 ? 1f : -1f, 1f, 1f);
        bossBody.anchoredPosition = Vector2.zero;
        DustEffect dust = DustEffect.PlayFor(bossImage, arena, settings.bossDustSeconds, settings.bossDustWind, settings.bossDustColor);
        // in the place of the boss: behind the characters
        if (dust != null) dust.transform.SetSiblingIndex(bossRoot.GetSiblingIndex() + 1);
        bossGroup.alpha = 0f;
        yield return new WaitForSeconds(settings.bossDustSeconds);
    }

    private IEnumerator Flee(Hero hero)
    {
        Vector2 from = hero.root.anchoredPosition;
        for (float time = 0f; time < 1f; time += Time.deltaTime)
        {
            hero.root.anchoredPosition = from + new Vector2(-rect.sizeDelta.x * 0.4f * time, 0f);
            yield return null;
        }
    }

    // ---- life bars and texts

    private void SetHp(Hero hero, int hp)
    {
        hero.hp = Mathf.Clamp(hp, 0, hero.maxHp);
        float left = hero.hp / (float)hero.maxHp;
        hero.fill.anchorMax = new Vector2(left, 1f);
        hero.fillImage.color = left >= 0.5f ? Color.Lerp(woundedColor, heroBarColor, (left - 0.5f) * 4f)
            : Color.Lerp(dyingColor, woundedColor, (left - 0.25f) * 4f);
        hero.hpText.text = hero.hp + "/" + hero.maxHp;
    }

    private void SetBossHp(int hp)
    {
        hp = Mathf.Clamp(hp, 0, bossMaxHp);
        bossFill.anchorMax = new Vector2(hp / (float)bossMaxHp, 1f);
        bossHpText.text = UIBuilder.Number(hp) + " / " + UIBuilder.Number(bossMaxHp);
    }

    private void Punch(RectTransform target, Vector2 offset, float duration)
    {
        if (target != null && isActiveAndEnabled) StartCoroutine(EncounterView.Punch(target, offset, duration));
    }

    private void Float(Vector2 position, string content, Color color, int size)
    {
        EncounterView.FloatText(rect, position, model, content, color, size);
    }

    /// <summary>Where a character stands, from the center of the panel.</summary>
    private Vector2 HeroPosition(Hero hero)
    {
        return PanelPosition(hero.root);
    }

    /// <summary>The middle of the boss, from the center of the panel.</summary>
    private Vector2 BossPosition()
    {
        return PanelPosition(bossRoot) + new Vector2(0f, bossRoot.sizeDelta.y * 0.5f);
    }

    private Vector2 PanelPosition(Transform other)
    {
        Vector2 local = rect.InverseTransformPoint(other.position);
        return local + Vector2.Scale(rect.rect.size, rect.pivot - new Vector2(0.5f, 0.5f));
    }
}
