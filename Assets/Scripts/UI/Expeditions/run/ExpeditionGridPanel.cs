using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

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
    /// Places of the grid that are free and stand one above the other, from the top: the lowest such places, like
    /// GetFreeSpot; null when the grid has no such room (a raid takes two places, see RaidPanel).
    /// </summary>
    public List<GameObject> GetConsecutiveFreeSpots(int size)
    {
        if (size <= 0) return null;
        // from the top of the screen to its bottom, whatever the order of the list
        List<GameObject> ordered = new List<GameObject>(positions);
        ordered.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
        List<GameObject> found = null;
        for (int start = 0; start + size <= ordered.Count; start++)
        {
            bool free = true;
            for (int i = start; i < start + size; i++)
            {
                if (ordered[i].transform.childCount > 0) free = false;
            }
            if (free) found = ordered.GetRange(start, size);
        }
        return found;
    }

    public GameObject GetFreeSpot(int size)
    {
        GameObject spot = null;
        positions.ForEach(delegate (GameObject position)
        {
            if (position.transform.childCount == 0) spot = position;
        });
        Debug.Log("freespot : " + spot);
        return spot;
    }

    public void sort()
    {

    }
}
