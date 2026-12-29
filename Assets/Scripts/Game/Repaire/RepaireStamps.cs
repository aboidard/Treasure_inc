using UnityEngine;

/// <summary>
/// The board of the stamps on the wall of the canteen: the stamps already on the path, and while the one of the day is to
/// take, a glow that breathes and a mark. Not there with a server that has no stamps (StampsManager).
/// </summary>
public class RepaireStamps : RepaireMover
{
    public GameObject board;
    [Tooltip("In the order of the path; the last stamp is the wheel drawn on the board")]
    public SpriteRenderer[] stamps;
    [Tooltip("Only while the stamp of the day is to take")]
    public SpriteRenderer glow;
    public GameObject mark;
    [Tooltip("In ticks; it divides Repaire.Loop to go on without a jump")]
    public int breath = 16;
    [Range(0f, 1f)] public float faintest = 0.35f;

    public override void Tick(int tick)
    {
        bool known = StampsManager.IsKnown;
        if (board.activeSelf != known) board.SetActive(known);
        if (!known) return;
        int placed = StampsManager.Instance.Path.stamps;
        for (int i = 0; i < stamps.Length; i++) stamps[i].enabled = i < placed;
        bool toTake = StampsManager.ToTake;
        glow.enabled = toTake;
        if (mark.activeSelf != toTake) mark.SetActive(toTake);
        float wave = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * (tick % breath) / breath);
        glow.color = new Color(1f, 1f, 1f, Mathf.Lerp(faintest, 1f, wave));
    }
}
