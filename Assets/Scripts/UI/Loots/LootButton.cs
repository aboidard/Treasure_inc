using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The chest of an expedition back home, waiting to be opened. Its content shows the best rarity of what the character
/// brings back, as the server told it when the expedition was sent (see ChestContent); nothing when it is empty.
/// </summary>
public class LootButton : MonoBehaviour
{
    public GameObject lootButton;
    public Expedition ex;
    /// <summary>The image of the content of the chest, and its sprite by rarity, from common to legendary.</summary>
    public Image content;
    public Sprite[] contentSprites;

    private void Start()
    {
        // an expedition the server told nothing of keeps the content of the prefab
        if (content != null && ex != null && ex.BestLoot(out string best))
        {
            ChestContent.Show(content, contentSprites, best);
        }
    }

    public void onClick()
    {
        SoundManager.Play(Sfx.ChestOpen);
        LootPanel.instance.ShowLoot(ex.expeditionId, "l'expedition \"" + ex.expeditionName + "\" "
            + (ex.failed ? "a tourné court..." : "est de retour !"));
        Destroy(lootButton);
    }
}
