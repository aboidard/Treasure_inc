using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The cross on the top right corner of every screen and of every window: it closes the one it is in. Laid out in the
/// prefab Resources/Prefabs/System/CloseCross, of which the scene and the prefabs hold their copies.
/// </summary>
[RequireComponent(typeof(Button), typeof(CanvasGroup))]
public class CloseCross : MonoBehaviour
{
    private const string Prefab = "Prefabs/System/CloseCross";

    [Tooltip("The windows inside the panel: while one is open, only its own cross is there")]
    public GameObject[] hiddenBy = new GameObject[0];

    private CanvasGroup group;

    /// <summary>What it does when it is not in a layer of Navigation (the windows of the arena).</summary>
    private Action onTouch;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        GetComponent<Button>().onClick.AddListener(() =>
        {
            if (onTouch != null) onTouch();
            else GetComponentInParent<ILayer>()?.Dismiss();
        });
    }

    private void LateUpdate()
    {
        bool hidden = false;
        foreach (GameObject window in hiddenBy) hidden |= window != null && window.activeSelf;
        group.alpha = hidden ? 0f : 1f;
        group.blocksRaycasts = !hidden;
    }

    /// <summary>The cross of a frame, added when it has none: a window built by code.</summary>
    /// <param name="onTouch">what it does; null to close the layer it is in</param>
    public static void Ensure(RectTransform frame, Action onTouch = null)
    {
        CloseCross cross = null;
        foreach (Transform child in frame)
        {
            if (cross == null) cross = child.GetComponent<CloseCross>();
        }
        if (cross == null)
        {
            CloseCross model = Resources.Load<CloseCross>(Prefab);
            if (model == null)
            {
                Debug.LogError("Resources/" + Prefab + " not found : no cross");
                return;
            }
            cross = Instantiate(model, frame, false);
            cross.name = model.name;
        }
        cross.onTouch = onTouch;
    }
}
