using UnityEngine;

/// <summary>The background of the scene, behind everything, in the color of the skin.</summary>
[RequireComponent(typeof(Camera))]
public class SkinCamera : SkinElement
{
    protected override void Apply(UISkin skin)
    {
        GetComponent<Camera>().backgroundColor = skin.sky;
    }
}
