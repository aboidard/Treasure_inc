using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sparks thrown from the center of its rectangle, that fall as they cool down: small squares, drawn as one mesh over
/// the interface (a ParticleSystem is not drawn by a canvas). See ForgeAnvil.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class HammerSparks : MaskableGraphic
{
    private struct Spark
    {
        public Vector2 position;
        public Vector2 speed;
        public float size;
        public float life;
        public float age;
    }

    [Tooltip("In units of the canvas per second, the slowest then the fastest")]
    public Vector2 speed = new Vector2(350f, 1000f);
    public float gravity = 2200f;
    [Tooltip("In seconds")]
    public Vector2 life = new Vector2(0.3f, 0.65f);
    [Tooltip("In units of the canvas")]
    public Vector2 size = new Vector2(8f, 18f);
    [Tooltip("How far from the center they start")]
    public float radius = 50f;
    [Tooltip("From the hottest to the coldest")]
    public Gradient heat = new Gradient
    {
        colorKeys = new[]
        {
            new GradientColorKey(new Color(1f, 1f, 0.85f), 0f),
            new GradientColorKey(new Color(1f, 0.85f, 0.25f), 0.3f),
            new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.7f),
            new GradientColorKey(new Color(0.7f, 0.12f, 0.05f), 1f),
        },
        alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) },
    };

    private readonly List<Spark> flying = new List<Spark>();

    /// <summary>Throws sparks in every direction, upwards rather than down.</summary>
    public void Burst(int count)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(-20f, 200f) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            flying.Add(new Spark
            {
                position = direction * Random.Range(0f, radius),
                speed = direction * Random.Range(speed.x, speed.y),
                size = Random.Range(size.x, size.y),
                life = Random.Range(life.x, life.y),
            });
        }
        SetVerticesDirty();
    }

    public void Clear()
    {
        flying.Clear();
        SetVerticesDirty();
    }

    void Update()
    {
        if (flying.Count == 0) return;
        float elapsed = Time.unscaledDeltaTime;
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            Spark spark = flying[i];
            spark.age += elapsed;
            if (spark.age >= spark.life)
            {
                flying.RemoveAt(i);
                continue;
            }
            spark.speed.y -= gravity * elapsed;
            spark.position += spark.speed * elapsed;
            flying[i] = spark;
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2 center = rectTransform.rect.center;
        int first = 0;
        foreach (Spark spark in flying)
        {
            float cooled = spark.age / spark.life;
            Color32 tint = color * heat.Evaluate(cooled);
            float half = spark.size * (1f - 0.5f * cooled) / 2f;
            Vector2 at = center + spark.position;
            mesh.AddVert(new Vector3(at.x - half, at.y - half), tint, Vector2.zero);
            mesh.AddVert(new Vector3(at.x - half, at.y + half), tint, Vector2.up);
            mesh.AddVert(new Vector3(at.x + half, at.y + half), tint, Vector2.one);
            mesh.AddVert(new Vector3(at.x + half, at.y - half), tint, Vector2.right);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
            first += 4;
        }
    }
}
