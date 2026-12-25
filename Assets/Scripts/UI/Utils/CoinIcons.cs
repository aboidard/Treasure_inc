using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>
/// Draws the icon of the gold in a text, wherever it keeps the place of one (Coins.Mark): the icon follows the size,
/// the lines and the transparency of the text. It is a child of the text, as large as it.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CoinIcons : MaskableGraphic
{
    private Text text;

    public override Texture mainTexture => Coins.Icon != null ? Coins.Icon.texture : s_WhiteTexture;

    /// <summary>Adds the icons to a text that holds an amount of gold; does nothing when it already has them.</summary>
    public static void Show(Text text)
    {
        if (text == null || string.IsNullOrEmpty(text.text) || !text.text.Contains(Coins.Mark)) return;
        foreach (Transform child in text.transform)
        {
            if (child.GetComponent<CoinIcons>() != null) return;
        }
        RectTransform rect = UIBuilder.Child("CoinIcons", text.transform, Vector2.zero, Vector2.one);
        // the same origin as the text, whose characters are placed from its pivot
        rect.pivot = text.rectTransform.pivot;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.gameObject.AddComponent<CoinIcons>().raycastTarget = false;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        text = transform.parent != null ? transform.parent.GetComponent<Text>() : null;
        if (text != null) text.RegisterDirtyVerticesCallback(SetVerticesDirty);
    }

    protected override void OnDisable()
    {
        if (text != null) text.UnregisterDirtyVerticesCallback(SetVerticesDirty);
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (text == null || Coins.Icon == null || string.IsNullOrEmpty(text.text)) return;
        string content = text.text;
        int mark = content.IndexOf(Coins.Mark, System.StringComparison.Ordinal);
        if (mark < 0) return;

        TextGenerator generator = text.cachedTextGenerator;
        // costs nothing when the text was just laid out
        generator.PopulateWithErrors(content, text.GetGenerationSettings(text.rectTransform.rect.size), text.gameObject);
        float unit = 1f / text.pixelsPerUnit;
        Vector4 uv = DataUtility.GetOuterUV(Coins.Icon);
        Color tint = new Color(1f, 1f, 1f, text.color.a);
        while (mark >= 0 && mark < generator.characterCount)
        {
            float width = 0f;
            for (int i = mark; i < mark + Coins.Mark.Length && i < generator.characterCount; i++)
            {
                width += generator.characters[i].charWidth;
            }
            UILineInfo line = LineOf(generator, mark);
            float side = Mathf.Min(width, line.height) * unit;
            Vector2 center = new Vector2(generator.characters[mark].cursorPos.x + width / 2f, line.topY - line.height / 2f) * unit;
            AddIcon(mesh, center, side / 2f, uv, tint);
            mark = content.IndexOf(Coins.Mark, mark + Coins.Mark.Length, System.StringComparison.Ordinal);
        }
    }

    private static UILineInfo LineOf(TextGenerator generator, int character)
    {
        int line = 0;
        while (line + 1 < generator.lineCount && generator.lines[line + 1].startCharIdx <= character) line++;
        return generator.lines[line];
    }

    private static void AddIcon(VertexHelper mesh, Vector2 center, float half, Vector4 uv, Color tint)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(center + new Vector2(-half, -half), tint, new Vector2(uv.x, uv.y));
        mesh.AddVert(center + new Vector2(-half, half), tint, new Vector2(uv.x, uv.w));
        mesh.AddVert(center + new Vector2(half, half), tint, new Vector2(uv.z, uv.w));
        mesh.AddVert(center + new Vector2(half, -half), tint, new Vector2(uv.z, uv.y));
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
