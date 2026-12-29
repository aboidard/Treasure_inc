using UnityEngine;

/// <summary>A page of the arena: a child of ArenaPanel that fills its frame.</summary>
public abstract class ArenaPage : MonoBehaviour
{
    protected ArenaPanel arena;

    protected static ArenaAPI State => ArenaManager.Instance.state;

    /// <summary>Once, before the first page is shown: the buttons.</summary>
    public void Prepare(ArenaPanel arena)
    {
        this.arena = arena;
        WillStart();
    }

    protected abstract void WillStart();

    /// <summary>The Back key: false when no page is before this one.</summary>
    public virtual bool GoBack() => false;

    /// <summary>Fills the page, each time it is shown.</summary>
    public abstract void Render();
}
