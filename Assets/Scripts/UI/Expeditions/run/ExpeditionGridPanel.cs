using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The places of the expeditions under way, one under the other, without any gap (the layout of the object in the scene).
/// The places that are taken always come first, from the top: when an expedition ends, those under it move up, so that no
/// touch between two of them reaches the hideout behind.
/// </summary>
public class ExpeditionGridPanel : MonoBehaviour
{
    public const int SIZE_S = 1;
    public const int SIZE_M = 2;
    public const int SIZE_L = 3;
    public const int SIZE_XL = 4;
    public const int SIZE_XXL = 5;

    public List<GameObject> positions;
    public static ExpeditionGridPanel instance;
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
        positions.ForEach(delegate (GameObject position)
        {
            if (position.transform.childCount > 0) Destroy(position.transform.GetChild(0).gameObject);
        });

    }

    private void Update()
    {
        Pack();
    }

    /// <summary>
    /// The places that are taken before the free ones, each in the order it had: the two places of a raid stay together.
    /// </summary>
    private void Pack()
    {
        if (!HasHole()) return;
        List<GameObject> ordered = FromTheTop();
        List<GameObject> packed = ordered.FindAll(place => place.transform.childCount > 0);
        packed.AddRange(ordered.FindAll(place => place.transform.childCount == 0));
        for (int i = 0; i < packed.Count; i++) packed[i].transform.SetSiblingIndex(i);
        // now: what follows the places (RaidPanel, the bar of ExpeditionFold) reads them during this frame
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
    }

    /// <summary>Whether a free place stands above one that is taken.</summary>
    private bool HasHole()
    {
        bool free = false;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform place = transform.GetChild(i);
            // a raid under way is there too, after the places
            if (!positions.Contains(place.gameObject)) continue;
            if (place.childCount == 0) free = true;
            else if (free) return true;
        }
        return false;
    }

    /// <summary>The places from the top of the screen to its bottom, whatever the order of the list.</summary>
    private List<GameObject> FromTheTop()
    {
        List<GameObject> ordered = new List<GameObject>(positions);
        ordered.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        return ordered;
    }

    /// <summary>How many places of the grid are free.</summary>
    public int FreeSpots()
    {
        int freeSpot = 0;
        positions.ForEach(delegate (GameObject position)
        {
            if (position.transform.childCount == 0) freeSpot++;
        });
        return freeSpot;
    }

    public bool isFreeSpot(int size)
    {
        return FreeSpots() >= size;
    }

    public GameObject GetConsecutiveFreeSpot(int size)
    {
        if (size == 0) return null;

        int consecutiveFreeSpot = 0;
        int maxConsecutiveFreeSpot = 0;
        GameObject spot = null;

        positions.ForEach(delegate (GameObject position)
        {
            if (position.transform.childCount == 0)
            {
                consecutiveFreeSpot++;
                if (maxConsecutiveFreeSpot < consecutiveFreeSpot)
                {
                    maxConsecutiveFreeSpot = consecutiveFreeSpot;
                }
            }
            else
            {
                consecutiveFreeSpot = 0;
            }
        });
        Debug.Log("maxConsecutiveFreeSpot : " + maxConsecutiveFreeSpot);
        return maxConsecutiveFreeSpot >= size ? spot : null;
    }

    /// <summary>
    /// Places of the grid that are free and stand one above the other, from the top: the first such places,
    /// like GetFreeSpot; null when the grid has no such room (a raid takes two places, see RaidPanel).
    /// </summary>
    public List<GameObject> GetConsecutiveFreeSpots(int size)
    {
        if (size <= 0) return null;
        // an expedition may have ended since the last frame
        Pack();
        List<GameObject> ordered = FromTheTop();
        for (int start = 0; start + size <= ordered.Count; start++)
        {
            bool free = true;
            for (int i = start; i < start + size; i++)
            {
                if (ordered[i].transform.childCount > 0) free = false;
            }
            if (free) return ordered.GetRange(start, size);
        }
        return null;
    }

    /// <summary>The first free place from the top, right under the expeditions under way.</summary>
    public GameObject GetFreeSpot(int size)
    {
        Pack();
        GameObject spot = FromTheTop().Find(place => place.transform.childCount == 0);
        Debug.Log("freespot : " + spot);
        return spot;
    }

    public void sort()
    {

    }
}
