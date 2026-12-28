using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A character in the arena: where it stands is set in the prefab, on the left or on the right of the sand.</summary>
public class ArenaFighterView : MonoBehaviour
{
    [Tooltip("Turned over for those on the right: the profiles look to the right")]
    public RectTransform body;
    public Image image;
    public GameObject bar;
    public RectTransform fill;

    private static readonly Color fallenColor = new Color(0.8f, 0.8f, 0.8f, 0.45f);

    /// <summary>What it is called in the line below the arena.</summary>
    public string Name { get; private set; }
    public int Hp { get; private set; }
    public int MaxHp { get; private set; }

    private bool down;
    private Coroutine punch;

    public void Show(ArenaFighterAPI fighter, Sprite sprite, string name)
    {
        StopAllCoroutines();
        punch = null;
        down = false;
        Name = name;
        MaxHp = Mathf.Max(1, fighter.maxHp);
        image.sprite = sprite;
        image.color = Color.white;
        body.anchoredPosition = Vector2.zero;
        body.localRotation = Quaternion.identity;
        bar.SetActive(true);
        SetHp(fighter.maxHp);
    }

    public void SetHp(int hp)
    {
        Hp = Mathf.Clamp(hp, 0, MaxHp);
        fill.anchorMax = new Vector2(Hp / (float)MaxHp, 1f);
    }

    /// <summary>It strikes: a step forward, towards the others.</summary>
    public void Lunge(float speed) => Punch(new Vector2(Mathf.Sign(body.localScale.x) * 34f, 0f), 0.2f / speed);

    /// <summary>It is hit: a step back.</summary>
    public void Shake(bool hard, float speed) => Punch(new Vector2(-Mathf.Sign(body.localScale.x) * (hard ? 20f : 10f), 0f), 0.15f / speed);

    private void Punch(Vector2 offset, float duration)
    {
        if (down || !isActiveAndEnabled) return;
        if (punch != null) StopCoroutine(punch);
        punch = StartCoroutine(EncounterView.Punch(body, offset, duration));
    }

    /// <summary>It falls on its back and stays there, faded.</summary>
    public void Fall(float duration)
    {
        if (down) return;
        SetHp(0);
        down = true;
        if (punch != null) StopCoroutine(punch);
        body.anchoredPosition = Vector2.zero;
        bar.SetActive(false);
        if (duration > 0f && isActiveAndEnabled) StartCoroutine(Falling(duration));
        else Lie(1f);
    }

    private IEnumerator Falling(float duration)
    {
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            Lie(time / duration);
            yield return null;
        }
        Lie(1f);
    }

    private void Lie(float how)
    {
        body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sign(body.localScale.x) * 90f * how);
        body.anchoredPosition = new Vector2(0f, -40f * how);
        image.color = Color.Lerp(Color.white, fallenColor, how);
    }

    /// <summary>A little jump of joy, at a moment of the end of the fight.</summary>
    public void Cheer(float time)
    {
        if (!down) body.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(time * 10f)) * 20f);
    }
}
