using UnityEngine;

/// <summary>Something of the hideout that moves with its clock (Repaire).</summary>
public abstract class RepaireMover : MonoBehaviour
{
    /// <param name="tick">from 0 to Repaire.Loop - 1, about eight times per second</param>
    public abstract void Tick(int tick);
}
