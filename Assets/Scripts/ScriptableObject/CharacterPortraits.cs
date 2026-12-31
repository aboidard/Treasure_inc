using UnityEngine;

/// <summary>
/// The portraits of the characters that are not in the TeamPanel of the scene (see CharacterArt): portraits[0] is
/// the character 4, the first one after the three every user starts with. Loaded from Resources/CharacterPortraits;
/// each portrait is the front frame of the sprite sheet of the character, in import/crew.
/// </summary>
[CreateAssetMenu(fileName = "CharacterPortraits", menuName = "ScriptableObject/CharacterPortraits")]
public class CharacterPortraits : ScriptableObject
{
    public Sprite[] portraits;
    [Tooltip("The same characters seen from the side, looking to the right, from the character 1")]
    public Sprite[] profiles;
    [Tooltip("The eyes of the same characters on their portrait, from the character 1: they shine in FeaturedCutIn")]
    public CharacterEyes[] eyes;
}

/// <summary>Where the eyes of a character are on its portrait, and the color they shine with in the dark.</summary>
[System.Serializable]
public class CharacterEyes
{
    [Tooltip("The eye on the left of the portrait, in pixels from its top left corner")]
    public Vector2 left;
    [Tooltip("The eye on the right of the portrait, in pixels from its top left corner")]
    public Vector2 right;
    public Color color = Color.white;
}
