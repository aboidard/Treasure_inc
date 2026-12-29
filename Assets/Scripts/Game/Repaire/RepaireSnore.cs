using UnityEngine;

/// <summary>The "Z" that rise from a sleeper, growing.</summary>
public class RepaireSnore : RepaireMover
{
    public int offset;
    public SpriteRenderer[] letters;
    [Tooltip("In pixels, right and up")]
    public Vector2 rise = new Vector2(12f, 30f);
    public Color fading = new Color(0.725f, 0.769f, 0.902f);

    public override void Tick(int tick)
    {
        for (int i = 0; i < letters.Length; i++)
        {
            float age = (tick + offset + i * (Repaire.Loop / letters.Length)) % Repaire.Loop / (float)Repaire.Loop;
            Transform letter = letters[i].transform;
            letter.localPosition = new Vector3(Mathf.Round(rise.x * age + 3f * Mathf.Sin(age * 9f)), Mathf.Round(rise.y * age), 0f) * Repaire.Pixel;
            letter.localScale = Vector3.one * (age < 1f / 3f ? 0.625f : age < 2f / 3f ? 0.75f : 1f);
            letters[i].color = age < 0.75f ? Color.white : fading;
        }
    }
}
