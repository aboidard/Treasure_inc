using UnityEngine;

/// <summary>
/// A small movement that starts again: pictures one after the other, a rotation, an appearance or a shift during a part of
/// the time. Its place in the prefab is the one at rest.
/// </summary>
public class RepaireLoop : RepaireMover
{
    [Tooltip("The length of the movement, in ticks; it divides Repaire.Loop to go on without a jump")]
    public int period = Repaire.Loop;
    [Tooltip("In ticks")]
    public int offset;

    [Header("Pictures")]
    public SpriteRenderer picture;
    public Sprite[] frames;
    public int ticksPerFrame = 1;

    [Header("Rotation, one angle per tick (the others at rest)")]
    public float[] angles;

    [Header("During the first ticks of the period")]
    [Tooltip("How many; 0: always")]
    public int active;
    [Tooltip("Not seen the rest of the time")]
    public bool hidden;
    [Tooltip("In pixels, when it starts")]
    public Vector2 shift;
    [Tooltip("In pixels, more at each tick")]
    public Vector2 step;

    private Vector3 rest;
    private bool known;

    public override void Tick(int tick)
    {
        if (!known)
        {
            known = true;
            rest = transform.localPosition;
        }
        int now = (tick + offset) % Mathf.Max(1, period);
        if (picture != null && frames.Length > 0) picture.sprite = frames[now / Mathf.Max(1, ticksPerFrame) % frames.Length];
        if (angles.Length > 0) transform.localRotation = Quaternion.Euler(0f, 0f, now < angles.Length ? angles[now] : 0f);
        if (active <= 0) return;
        bool on = now < active;
        if (hidden && picture != null) picture.enabled = on;
        transform.localPosition = on ? rest + (Vector3)(shift + step * now) * Repaire.Pixel : rest;
    }
}
