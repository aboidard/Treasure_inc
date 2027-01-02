using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The stars of a character, side by side, those to come drawn dark. Its look is in the prefabs of
/// Resources/Prefabs/Awakening; PortraitStars, ListStars and DetailsStars also hold its place on what they are put on.
/// </summary>
public class StarRow : MonoBehaviour
{
    private const string Folder = "Prefabs/Awakening/";
    public const string OnPortrait = "PortraitStars";
    public const string InList = "ListStars";
    public const string InDetails = "DetailsStars";

    public Image[] stars;
    public Sprite lit;
    public Sprite unlit;

    /// <summary>A row of a prefab, hidden; null when the prefab is missing.</summary>
    public static StarRow Create(string prefab, Transform parent)
    {
        StarRow model = Resources.Load<StarRow>(Folder + prefab);
        if (model == null)
        {
            Debug.LogError("Resources/" + Folder + prefab + " not found : no stars");
            return null;
        }
        StarRow row = Instantiate(model, parent, false);
        row.name = model.name;
        row.gameObject.SetActive(false);
        return row;
    }

    /// <summary>Shows the stars of a character; hidden when it has none to light, or from a server older than the stars.</summary>
    public void Show(Awakening character)
    {
        if (character != null && character.HasStars) Show(character.stars.Value, character.MaxStars);
        else gameObject.SetActive(false);
    }

    public void Show(int count, int max)
    {
        gameObject.SetActive(max > 0);
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].gameObject.SetActive(i < max);
            stars[i].sprite = i < count ? lit : unlit;
        }
    }
}
