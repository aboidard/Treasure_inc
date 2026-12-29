using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The small button of the news, at the top of the screen after those of the quests and of the gifts: it opens
/// NewsWindow again. It is laid out in the editor (HUDPanel/NewsButton of MainScene).
/// </summary>
[RequireComponent(typeof(Button))]
public class NewsButton : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(NewsWindow.Toggle);
    }
}
