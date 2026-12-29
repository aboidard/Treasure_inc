using UnityEngine;

/// <summary>The sparks of a tool that strikes: its children fly away from it, then fall.</summary>
public class RepaireSparks : RepaireMover
{
    [Tooltip("In ticks, from one strike to the next")]
    public int period = 8;
    [Tooltip("How many ticks they are seen")]
    public int active = 3;
    [Tooltip("In pixels, right and up; one for each spark")]
    public Vector2[] speeds;
    public SpriteRenderer[] sparks;
    [Tooltip("From the hottest to the coldest")]
    public Color[] colors;

    public override void Tick(int tick)
    {
        int age = tick % period + 1;
        bool on = age <= active;
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i].enabled = on;
            if (!on) continue;
            Vector2 flown = speeds[i] * age * 1.6f + new Vector2(0f, -age * age * 1.1f);
            sparks[i].transform.localPosition = new Vector3(Mathf.Round(flown.x), Mathf.Round(flown.y), 0f) * Repaire.Pixel;
            sparks[i].color = colors[Mathf.Min(colors.Length - 1, age / 2)];
        }
    }
}
