using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A grid cut in two by a bar as wide as its columns: the cells after the bar start again on a new row, below it. The
/// bar is a child of the grid that ignores the layout (LayoutElement), so that it is not a cell; its height is its own.
/// While there is no bar, or it is hidden, this is a plain grid. For a grid with a fixed number of columns, filled row
/// by row from the upper left corner.
/// </summary>
public class SplitGridLayoutGroup : GridLayoutGroup
{
    private RectTransform bar;

    /// <summary>The bar, already a child of the grid; null for none.</summary>
    public RectTransform Bar
    {
        get => bar;
        set
        {
            bar = value;
            SetDirty();
        }
    }

    private bool IsSplit => bar != null && bar.gameObject.activeInHierarchy && bar.parent == transform;

    private int Columns => Mathf.Max(1, constraintCount);

    /// <summary>The number of cells before the bar.</summary>
    private int CellsBefore()
    {
        int index = bar.GetSiblingIndex();
        int count = 0;
        while (count < rectChildren.Count && rectChildren[count].GetSiblingIndex() < index) count++;
        return count;
    }

    private int RowsOf(int cells) => (cells + Columns - 1) / Columns;

    public override void CalculateLayoutInputVertical()
    {
        base.CalculateLayoutInputVertical();
        if (!IsSplit) return;
        int before = CellsBefore();
        int rows = RowsOf(before) + RowsOf(rectChildren.Count - before);
        float height = padding.vertical + rows * (cellSize.y + spacing.y) + bar.rect.height;
        SetLayoutInputForAxis(height, height, -1, 1);
    }

    public override void SetLayoutVertical()
    {
        base.SetLayoutVertical();
        if (!IsSplit) return;
        int before = CellsBefore();
        float top = padding.top + RowsOf(before) * (cellSize.y + spacing.y);
        SetChildAlongAxis(bar, 0, padding.left, Columns * (cellSize.x + spacing.x) - spacing.x);
        SetChildAlongAxis(bar, 1, top);
        top += bar.rect.height + spacing.y;
        for (int i = before; i < rectChildren.Count; i++)
        {
            int cell = i - before;
            SetChildAlongAxis(rectChildren[i], 0, padding.left + cell % Columns * (cellSize.x + spacing.x), cellSize.x);
            SetChildAlongAxis(rectChildren[i], 1, top + cell / Columns * (cellSize.y + spacing.y), cellSize.y);
        }
    }
}
