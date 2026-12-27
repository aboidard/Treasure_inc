using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>
/// An image that crumbles to dust: each pixel of its sprite is a grain. A front crosses the image from left to right;
/// the grains it reaches fly off to the right and up, turn to ash and fade out. The object destroys itself at the end.
/// All the grains are one mesh, drawn in one go (no particle system, no object by grain).
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class DustEffect : MaskableGraphic
{
    /// <summary>Above this number of grains, a grain takes several pixels of the sprite (a mesh is limited to 65000 vertices).</summary>
    private const int maxGrains = 4000;
    /// <summary>How ragged the front is, as a part of the time it takes to cross the image.</summary>
    private const float raggedness = 0.35f;

    private struct Grain
    {
        public Vector2 center;
        public Vector2 uvMin;
        public Vector2 uvMax;
        public Vector2 speed;
        public float start;
        public float phase;
    }

    private Sprite sprite;
    private Grain[] grains;
    private Vector2 half;
    private float swirl;
    private float life;
    private float duration;
    private float elapsed;
    private Color ash;

    public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;

    /// <summary>The same dust, slowed down or sped up to last exactly this long, from the first grain to the last.</summary>
    public static DustEffect PlayFor(Image image, RectTransform parent, float seconds, Vector2 wind, Color ash)
    {
        float life = seconds * 0.5f;
        return Play(image, parent, (seconds - life) / (1f + raggedness), life, wind, ash);
    }

    /// <summary>
    /// Puts, in the given parent, dust with the place, size and sprite of the image. The image itself is not touched:
    /// the caller hides it.
    /// </summary>
    /// <param name="crumble">Seconds the front takes to cross the image.</param>
    /// <param name="life">Seconds a grain flies before it is gone.</param>
    /// <param name="wind">How far a grain flies, in the units of the parent.</param>
    /// <param name="ash">The color the grains are multiplied by at the end of their flight.</param>
    public static DustEffect Play(Image image, RectTransform parent, float crumble, float life, Vector2 wind, Color ash)
    {
        if (image == null || image.sprite == null) return null;
        RectTransform source = image.rectTransform;
        GameObject dust = new GameObject("Dust", typeof(RectTransform));
        dust.layer = image.gameObject.layer;
        RectTransform rect = (RectTransform)dust.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.position = source.TransformPoint(source.rect.center);

        // the size is taken as seen from the parent, so that the scale of the image counts but not the wind's
        Vector2 size = source.rect.size;
        if (image.preserveAspect)
        {
            Vector2 pixels = image.sprite.rect.size;
            size = pixels * Mathf.Min(size.x / pixels.x, size.y / pixels.y);
        }
        Vector3 scale = source.lossyScale;
        Vector3 parentScale = parent.lossyScale;
        // an image turned over (negative scale) keeps its look, and crumbles from left to right all the same
        float width = size.x * scale.x / parentScale.x;
        rect.sizeDelta = new Vector2(Mathf.Abs(width), size.y * scale.y / parentScale.y);

        DustEffect effect = dust.AddComponent<DustEffect>();
        effect.raycastTarget = false;
        effect.color = image.color;
        effect.Build(image.sprite, rect.sizeDelta, Mathf.Max(0.01f, crumble), Mathf.Max(0.01f, life), wind, ash, width < 0f);
        return effect;
    }

    private void Build(Sprite source, Vector2 size, float crumble, float grainLife, Vector2 wind, Color ashColor, bool mirrored)
    {
        sprite = source;
        life = grainLife;
        ash = ashColor;
        duration = crumble * (1f + raggedness) + life;

        // the transparent border of the sprite may be cut from its texture
        Vector4 uv = DataUtility.GetOuterUV(source);
        Vector4 padding = DataUtility.GetPadding(source);
        if (mirrored)
        {
            (uv.x, uv.z) = (uv.z, uv.x);
            (padding.x, padding.z) = (padding.z, padding.x);
        }
        Vector2 unit = new Vector2(size.x / source.rect.width, size.y / source.rect.height);
        Vector2 origin = new Vector2(padding.x * unit.x, padding.y * unit.y) - size / 2f;
        float width = source.rect.width - padding.x - padding.z;
        float height = source.rect.height - padding.y - padding.w;
        float step = Mathf.Max(1f, Mathf.Ceil(Mathf.Sqrt(width * height / maxGrains)));
        int cols = Mathf.Max(1, Mathf.RoundToInt(width / step));
        int rows = Mathf.Max(1, Mathf.RoundToInt(height / step));
        Vector2 grain = new Vector2(width * unit.x / cols, height * unit.y / rows);
        half = grain / 2f;
        swirl = grain.y * 2f;

        grains = new Grain[cols * rows];
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                grains[row * cols + col] = new Grain
                {
                    center = origin + new Vector2((col + 0.5f) * grain.x, (row + 0.5f) * grain.y),
                    uvMin = new Vector2(Mathf.Lerp(uv.x, uv.z, (float)col / cols), Mathf.Lerp(uv.y, uv.w, (float)row / rows)),
                    uvMax = new Vector2(Mathf.Lerp(uv.x, uv.z, (col + 1f) / cols), Mathf.Lerp(uv.y, uv.w, (row + 1f) / rows)),
                    speed = new Vector2(wind.x * Random.Range(0.4f, 1.3f), wind.y * Random.Range(-0.1f, 1.4f)),
                    start = crumble * ((col + 0.5f) / cols + Random.value * raggedness),
                    phase = Random.value * Mathf.PI * 2f,
                };
            }
        }
        SetAllDirty();
    }

    private void Update()
    {
        if (grains == null) return;
        elapsed += Time.deltaTime;
        if (elapsed >= duration) Destroy(gameObject);
        else SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (grains == null) return;
        int count = 0;
        foreach (Grain grain in grains)
        {
            float t = Mathf.Max(0f, (elapsed - grain.start) / life);
            if (t >= 1f) continue;

            // slow to leave, then carried away by the wind
            Vector2 center = grain.center + grain.speed * (t * t);
            center.y += (Mathf.Sin(grain.phase + t * 6f) - Mathf.Sin(grain.phase)) * swirl * t;
            Vector2 size = half * (1f - 0.35f * t);
            Color tint = color * Color.Lerp(Color.white, ash, t);
            tint.a *= 1f - t * t * t;
            Color32 vertexColor = tint;

            mesh.AddVert(new Vector3(center.x - size.x, center.y - size.y), vertexColor, grain.uvMin);
            mesh.AddVert(new Vector3(center.x - size.x, center.y + size.y), vertexColor, new Vector2(grain.uvMin.x, grain.uvMax.y));
            mesh.AddVert(new Vector3(center.x + size.x, center.y + size.y), vertexColor, grain.uvMax);
            mesh.AddVert(new Vector3(center.x + size.x, center.y - size.y), vertexColor, new Vector2(grain.uvMax.x, grain.uvMin.y));
            mesh.AddTriangle(count, count + 1, count + 2);
            mesh.AddTriangle(count + 2, count + 3, count);
            count += 4;
        }
    }
}
