using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A fight of five against five. The server played it: the page only shows its events at their time, like the raids
/// (RaidPanel). An attack ends on the window of its result; a training stays there, to be tried again.
/// </summary>
public class ArenaFightPage : ArenaPage
{
    public Text mine;
    public Text theirs;
    public Text clock;
    public RectTransform mineFill;
    public RectTransform theirsFill;
    [Tooltip("The sand: the texts of the hits fly over it")]
    public RectTransform stage;
    [Tooltip("The two in front, then the three behind")]
    public ArenaFighterView[] attackers;
    public ArenaFighterView[] defenders;
    [Tooltip("The last skill used")]
    public Text line;
    [Tooltip("Victory or defeat, over the sand at the end")]
    public Text verdict;

    [Header("An attack")]
    public GameObject attackButtons;
    public Button speedButton;
    public Button skipButton;

    [Header("A training")]
    public GameObject trainingButtons;
    public Button trainingSpeedButton;
    public Button changeButton;
    public Button againButton;

    private const float soundVolume = 0.4f;
    private const float endPause = 1.6f;
    private static readonly Color damageColor = new Color(1f, 0.95f, 0.85f);
    private static readonly Color hurtColor = new Color(1f, 0.55f, 0.5f);
    private static readonly Color criticalColor = new Color(1f, 0.9f, 0.25f);
    private static readonly Color healColor = new Color(0.45f, 1f, 0.5f);
    private static readonly Color poisonColor = new Color(0.7f, 1f, 0.3f);
    private static readonly Color skillColor = new Color(0.65f, 0.9f, 1f);

    /// <summary>Kept from one fight to the next.</summary>
    private static bool fast;

    private ArenaFightAPI fight;
    private ArenaFighterView[] fighters;
    private string level;
    private Action onEnd;
    private bool skipped;

    private float Speed => fast ? 2f : 1f;

    /// <summary>From the first blow to what follows the last one.</summary>
    public bool IsPlaying { get; private set; }
    public bool IsTraining => onEnd == null;

    protected override void WillStart()
    {
        fighters = attackers.Concat(defenders).ToArray();
        speedButton.onClick.AddListener(ToggleSpeed);
        trainingSpeedButton.onClick.AddListener(ToggleSpeed);
        skipButton.onClick.AddListener(() => skipped = true);
        changeButton.onClick.AddListener(() => arena.training.ChangeTeam());
        againButton.onClick.AddListener(() => arena.Train(level));
    }

    public override void Render()
    {
        string text = L.T(fast ? "arena.speed.normal" : "arena.speed.fast");
        speedButton.GetComponentInChildren<Text>(true).text = text;
        trainingSpeedButton.GetComponentInChildren<Text>(true).text = text;
    }

    private void ToggleSpeed()
    {
        fast = !fast;
        Render();
    }

    public void PlayAttack(ArenaAttackAPI attack, string opponent)
    {
        Play(attack.fight, opponent, null, () => arena.result.Show(attack, opponent));
    }

    public void PlayTraining(ArenaTrainingAPI training)
    {
        level = training.level;
        Play(training.fight, L.T("arena.dummies"), arena.Dummy(training.level), null);
    }

    /// <param name="dummy">what the defenders look like; null for characters</param>
    private void Play(ArenaFightAPI fight, string opponent, Sprite dummy, Action onEnd)
    {
        this.fight = fight;
        this.onEnd = onEnd;
        skipped = false;
        attackButtons.SetActive(onEnd != null);
        trainingButtons.SetActive(onEnd == null);
        skipButton.interactable = true;
        mine.text = L.T("arena.you");
        theirs.text = opponent;
        line.text = "";
        verdict.text = "";
        for (int i = 0; i < fighters.Length; i++)
        {
            bool attacks = i < attackers.Length;
            ArenaFighterAPI fighter = attacks ? fight.attackers[i] : fight.defenders[i - attackers.Length];
            bool isDummy = !attacks && dummy != null;
            fighters[i].Show(fighter, isDummy ? dummy : CharacterArt.Profile(fighter.num),
                isDummy ? L.T("arena.dummy") : fighter.DisplayName);
        }
        ShowTotals();
        StopAllCoroutines();
        IsPlaying = true;
        StartCoroutine(Playing());
    }

    private IEnumerator Playing()
    {
        clock.text = "0:00";
        Float(Vector2.zero, L.T("raid.fight"), criticalColor, 76);
        SoundManager.Play(Sfx.EventReach, 0.8f, 0.8f);
        for (float wait = 0f; wait < 0.8f && !skipped; wait += Time.deltaTime * Speed) yield return null;

        List<ArenaEventAPI> events = fight.events;
        int next = 0;
        for (float time = 0f; time < fight.duration && !skipped; time += Time.deltaTime * 1000f * Speed)
        {
            while (next < events.Count && events[next].t <= time) Show(events[next++]);
            ShowClock(time);
            yield return null;
        }
        End();
        while (next < events.Count && !skipped) Show(events[next++]);

        for (float time = 0f; time < endPause / Speed; time += Time.deltaTime)
        {
            foreach (ArenaFighterView winner in fight.win ? attackers : defenders) winner.Cheer(time);
            yield return null;
        }
        IsPlaying = false;
        // the player was asked whether they leave: there is nothing left to leave
        arena.confirm.Cancel();
        onEnd?.Invoke();
    }

    /// <summary>The fight goes on without the player: what the server decided stands.</summary>
    public void Leave()
    {
        StopAllCoroutines();
        IsPlaying = false;
        if (IsTraining) arena.ShowPage(arena.training);
        else arena.Reload(() => arena.ShowPage(arena.home));
    }

    /// <summary>A training that is over stays there: back to the choice of the dummies.</summary>
    public override bool GoBack()
    {
        arena.ShowPage(arena.training);
        return true;
    }

    /// <summary>Everyone as the server left them, whatever was shown until then.</summary>
    private void End()
    {
        skipButton.interactable = false;
        ShowClock(fight.duration);
        for (int i = 0; i < fighters.Length; i++)
        {
            int hp = i < attackers.Length ? fight.attackers[i].hpEnd : fight.defenders[i - attackers.Length].hpEnd;
            if (hp <= 0) fighters[i].Fall(0f);
            else fighters[i].SetHp(hp);
        }
        ShowTotals();
        line.text = fight.timeUp ? L.T("arena.time_up") : "";
        verdict.text = L.T(fight.win ? "raid.victory" : "raid.defeat");
        SoundManager.Play(fight.win ? Sfx.RareItem : Sfx.Defeat);
    }

    private void Show(ArenaEventAPI e)
    {
        ArenaFighterView by = fighters[e.by];
        ArenaFighterView target = fighters[e.target];
        bool attacks = e.by < attackers.Length;
        Vector2 at = Over(target) + new Vector2(UnityEngine.Random.Range(-24f, 24f), UnityEngine.Random.Range(-10f, 10f));
        switch (e.type)
        {
            case RaidEventAPI.HIT:
                bool indirect = e.skill == "poison" || e.skill == "thorns";
                if (!indirect) by.Lunge(Speed);
                target.Shake(e.crit, Speed);
                Color color = e.skill == "poison" ? poisonColor : attacks ? damageColor : hurtColor;
                if (e.crit) Float(at + new Vector2(0f, 44f), L.T("arena.critical"), criticalColor, 34);
                Float(at, "-" + UIBuilder.Number(e.amount), e.crit ? criticalColor : color, e.crit ? 46 : 36);
                SoundManager.Play(e.crit ? Sfx.CriticalHit : attacks ? Sfx.Hit : Sfx.Hurt, indirect ? 1.4f : 1f, soundVolume);
                break;
            case RaidEventAPI.HEAL:
                if (e.amount > 0) Float(at, "+" + UIBuilder.Number(e.amount), healColor, 36);
                break;
            case RaidEventAPI.DODGE:
                Float(at, L.T(e.skill == "last_stand" ? "run.untouchable" : "run.dodge"), skillColor, 32);
                break;
            case RaidEventAPI.DOWN:
                target.Fall(0.35f / Speed);
                Float(Over(target), L.T("arena.down"), Color.white, 34);
                SoundManager.Play(Sfx.MonsterDown, 0.8f, soundVolume);
                break;
        }
        if (e.type != RaidEventAPI.DOWN) target.SetHp(e.hp);
        Tell(e, by);
        ShowTotals();
    }

    /// <summary>The line below the arena: a skill that was used, and by whom. Those that work at each blow say nothing.</summary>
    private void Tell(ArenaEventAPI e, ArenaFighterView by)
    {
        if (string.IsNullOrEmpty(e.skill) || e.skill == "thorns" || e.skill == "dodge") return;
        // the poison is told when it is given, not each time it hurts
        if (e.skill == "poison" && e.type == RaidEventAPI.HIT) return;
        if (e.skill == "last_stand" && e.type == RaidEventAPI.DODGE) return;
        if ((e.skill == "drain" || e.skill == "healing_aura" || e.skill == "regeneration") && e.type == RaidEventAPI.HEAL) return;
        string name = Equipment.SkillName(e.skill);
        line.text = L.Highlight(L.F("arena.uses", name, L.F("skill." + e.skill + ".arena_use", by.Name)));
        SoundManager.Play(Sfx.SkillUse, 1f, soundVolume);
    }

    private void ShowTotals()
    {
        mineFill.anchorMax = new Vector2(Share(attackers), 1f);
        // empties towards the edge, like in the games of combat
        theirsFill.anchorMin = new Vector2(1f - Share(defenders), 0f);
    }

    private static float Share(ArenaFighterView[] team) => team.Sum(fighter => fighter.Hp) / (float)team.Sum(fighter => fighter.MaxHp);

    private void ShowClock(float time)
    {
        int seconds = (int)(time / 1000f);
        clock.text = seconds / 60 + ":" + (seconds % 60).ToString("00");
    }

    private void Float(Vector2 position, string text, Color color, int size)
    {
        // a long word over those standing at the edge would leave the sand
        float room = Mathf.Max(0f, (stage.rect.width - text.Length * size * 0.75f) / 2f);
        position.x = Mathf.Clamp(position.x, -room, room);
        EncounterView.FloatText(stage, position, line, text, color, size);
    }

    /// <summary>Above the head of a character, from the center of the sand.</summary>
    private Vector2 Over(ArenaFighterView fighter)
    {
        Vector2 local = stage.InverseTransformPoint(fighter.transform.position);
        return local - stage.rect.center + new Vector2(0f, 90f);
    }
}
