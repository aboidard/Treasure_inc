using System;
using UnityEngine;

/// <summary>
/// The showcase of the hideout: each place holds the item the player shows there (ShowcaseManager), outlined in the color
/// of its rarity, or the mark of an empty place. The places are laid out in the prefab, their origin where an item stands.
/// </summary>
public class RepaireShowcase : RepaireMover
{
    [Serializable]
    public class Place
    {
        [Tooltip("Its origin is the bottom of the item, in the middle")]
        public Transform stand;
        public SpriteRenderer item;
        [Tooltip("Copies of the item behind it, one pixel aside, in one color")]
        public SpriteRenderer[] outline;
        public GameObject empty;
        public GameObject sheen;
        [NonSerialized] public Item shown;
    }

    [Tooltip("In the order of their numbers, from 1")]
    public Place[] places;
    [Tooltip("The height of a whole picture of an item, in pixels of the drawing")]
    public float itemSize = 32f;
    [Tooltip("Common, uncommon, rare, epic, legendary")]
    public Color[] outlineColors;

    private bool drawn;
    private bool known;

    public override void Tick(int tick)
    {
        ShowcaseManager manager = ShowcaseManager.Instance;
        bool changed = !drawn || known != manager.IsKnown;
        for (int i = 0; i < places.Length; i++)
        {
            Item item = manager.At(i + 1);
            if (changed || places[i].shown != item) Draw(places[i], item, manager.IsKnown);
        }
        drawn = true;
        known = manager.IsKnown;
    }

    private void Draw(Place place, Item item, bool open)
    {
        place.shown = item;
        bool full = item != null && item.graphics != null;
        place.stand.gameObject.SetActive(full);
        place.sheen.SetActive(full);
        // without a showcase on the server, nothing invites the player to fill it
        place.empty.SetActive(!full && open);
        if (!full) return;
        Sprite sprite = item.graphics;
        float scale = itemSize * Repaire.Pixel / sprite.bounds.size.y;
        place.item.sprite = sprite;
        // the drawing stands on the base, whatever is empty under it in its picture
        float bottom = float.MaxValue;
        foreach (Vector2 vertex in sprite.vertices) bottom = Mathf.Min(bottom, vertex.y);
        Vector3 position = new Vector3(-sprite.bounds.center.x * scale, -bottom * scale, 0f);
        place.item.transform.localPosition = position;
        place.item.transform.localScale = new Vector3(scale, scale, 1f);
        Color color = outlineColors[RankOf(item.rarity)];
        for (int i = 0; i < place.outline.Length; i++)
        {
            SpriteRenderer copy = place.outline[i];
            copy.sprite = sprite;
            copy.color = color;
            copy.transform.localPosition = position + Aside(i) * Repaire.Pixel;
            copy.transform.localScale = place.item.transform.localScale;
        }
    }

    private static Vector3 Aside(int copy)
    {
        switch (copy)
        {
            case 0: return Vector3.left;
            case 1: return Vector3.right;
            case 2: return Vector3.up;
            default: return Vector3.down;
        }
    }

    private static int RankOf(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Uncommon: return 1;
            case Rarity.Rare: return 2;
            case Rarity.Epic: return 3;
            case Rarity.Legendary: return 4;
            default: return 0;
        }
    }
}
