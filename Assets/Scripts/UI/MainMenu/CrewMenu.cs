using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The small menu opened by the "équipe" button of the main menu: the crew (TeamPanel), the recruitment
/// (RecruitPanel), the forge (ForgePanel) or the shop (ShopPanel). It is built by code above the button, on top of
/// the canvas; a click anywhere else closes it.
/// </summary>
public class CrewMenu : MonoBehaviour
{
    private static CrewMenu instance;

    private static readonly Vector2 boxSize = new Vector2(460f, 550f);
    private const float margin = 16f;

    private RectTransform box;

    /// <summary>Whether the menu is on the screen.</summary>
    public static bool IsOpen => instance != null && instance.gameObject.activeSelf;

    /// <summary>The buttons of the menu; null while the menu was never opened.</summary>
    public static RectTransform TeamButton => instance != null ? instance.box.Find("Team") as RectTransform : null;
    public static RectTransform RecruitButton => instance != null ? instance.box.Find("Recruit") as RectTransform : null;

    /// <summary>Opens the menu above the button, or closes it when it is open.</summary>
    public static void Toggle(RectTransform button)
    {
        if (instance != null && instance.gameObject.activeSelf)
        {
            instance.Close();
            return;
        }
        if (instance == null)
        {
            Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform root = UIBuilder.Child("CrewMenu", canvas.transform, Vector2.zero, Vector2.one);
            instance = root.gameObject.AddComponent<CrewMenu>();
            instance.Build();
        }
        // the screen under way is left as soon as the menu opens
        UIManager.instance.CloseAllPanel();
        instance.transform.SetAsLastSibling();
        instance.gameObject.SetActive(true);
        instance.Place(button);
        SoundManager.Play(Sfx.PanelOpen, 1.3f);
    }

    private void Build()
    {
        // invisible, but it takes the clicks made outside of the menu
        Image blocker = UIBuilder.Image(GetComponent<RectTransform>(), null, new Color(0f, 0f, 0f, 0f), true);
        Button outside = gameObject.AddComponent<Button>();
        outside.targetGraphic = blocker;
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(Close);

        box = UIBuilder.Child("Box", transform, new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
        Image frame = UIBuilder.Image(box, UIBuilder.ModelPanel.sprite, Color.white, true);
        frame.type = UIBuilder.ModelPanel.type;

        UIBuilder.Button(UIBuilder.Child("Team", box, new Vector2(0.08f, 0.765f), new Vector2(0.92f, 0.95f)),
            L.T("menu.team"), 52, () =>
            {
                Close();
                TeamPanel.instance.OpenTeam();
            });
        UIBuilder.Button(UIBuilder.Child("Recruit", box, new Vector2(0.08f, 0.527f), new Vector2(0.92f, 0.712f)),
            L.T("menu.recruit"), 52, () =>
            {
                Close();
                RecruitPanel.instance.OpenRecruit();
            });
        UIBuilder.Button(UIBuilder.Child("Forge", box, new Vector2(0.08f, 0.288f), new Vector2(0.92f, 0.473f)),
            L.T("menu.forge"), 52, () =>
            {
                Close();
                ForgePanel.instance.OpenForge();
            });
        UIBuilder.Button(UIBuilder.Child("Shop", box, new Vector2(0.08f, 0.05f), new Vector2(0.92f, 0.235f)),
            L.T("menu.shop"), 52, () =>
            {
                Close();
                ShopPanel.instance.OpenShop();
            });
    }

    /// <summary>Just above the button, without leaving the screen.</summary>
    private void Place(RectTransform button)
    {
        RectTransform root = GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        button.GetWorldCorners(corners);
        Vector2 topLeft = root.InverseTransformPoint(corners[1]);
        Vector2 topRight = root.InverseTransformPoint(corners[2]);
        Rect area = root.rect;

        float x = (topLeft.x + topRight.x) / 2f;
        float y = topLeft.y + margin + boxSize.y / 2f;
        float xLimit = Mathf.Max(0f, area.width / 2f - boxSize.x / 2f - margin);
        float yLimit = Mathf.Max(0f, area.height / 2f - boxSize.y / 2f - margin);
        x = Mathf.Clamp(x, area.center.x - xLimit, area.center.x + xLimit);
        y = Mathf.Clamp(y, area.center.y - yLimit, area.center.y + yLimit);
        box.localPosition = new Vector3(x, y, 0f);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }
}
