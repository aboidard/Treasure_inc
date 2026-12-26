using UnityEngine;
using UnityEngine.UI;

public class MessagePanel : MonoBehaviour
{
    public static MessagePanel instance;
    public Text messageTitle;
    public Text messageText;
    public GameObject messagePanel;

    void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("plus d'une instance de " + this.GetType().Name + " dans la scène");
            return;
        }
        instance = this;
    }
    private void Start()
    {
        this.messagePanel.SetActive(false);
    }

    private int shownFrame;

    /// <summary>A click or a touch outside the message closes it.</summary>
    private void Update()
    {
        if (!messagePanel.activeSelf || Time.frameCount == shownFrame || !Input.GetMouseButtonDown(0)) return;
        Canvas canvas = messagePanel.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.rootCanvas.worldCamera : null;
        if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)messagePanel.transform, Input.mousePosition, camera))
        {
            CloseMessage();
        }
    }

    /// <param name="sound">played with the message: most of them tell that something went wrong</param>
    public void DisplayMessage(string title, string text, Sfx sound = Sfx.Error)
    {
        SoundManager.Play(sound);
        this.messagePanel.transform.position = new Vector3(Screen.width / 2, Screen.height / 2, 0);
        this.messagePanel.SetActive(true);
        shownFrame = Time.frameCount;
        // above every window, the events one included, that may have been opened after it
        Canvas canvas = this.messagePanel.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = this.messagePanel.AddComponent<Canvas>();
            this.messagePanel.AddComponent<GraphicRaycaster>();
        }
        canvas.overrideSorting = true;
        canvas.sortingOrder = 700;
        this.messageTitle.text = title;
        Coins.Write(this.messageText, text);
    }

    public void CloseMessage()
    {
        this.messagePanel.SetActive(false);
    }
}
