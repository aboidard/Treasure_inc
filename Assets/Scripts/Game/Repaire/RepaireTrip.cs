using System;
using UnityEngine;

/// <summary>
/// The round of who arranges the showcase: gems taken in the treasure room, up the ladder, one put on each shelf, then back
/// down. The stops are objects of the prefab, at the feet of the character, each one straight above or beside the one
/// before; after the last one the round starts again. It is longer than Repaire.Loop, so it counts its own ticks.
/// </summary>
public class RepaireTrip : MonoBehaviour
{
    /// <summary>The numbers are in the prefab: a new one goes at the end.</summary>
    public enum Act { None = 0, Take = 1, Store = 2 }

    [Serializable]
    public class Stop
    {
        public Transform place;
        public Act act;
        [Tooltip("In ticks, turned towards the wall")]
        public int wait;
        [Tooltip("Where the gem goes")]
        public Transform shelf;
    }

    private const int reach = 4;
    private static readonly int[] steps = { 0, 1, 2, 1 };

    public Stop[] stops;
    [Header("In pixels of the drawing, per tick")]
    public float walkSpeed = 3f;
    public float climbSpeed = 8f;

    [Header("What is carried")]
    [Tooltip("One for each stop that stores, in their order")]
    public SpriteRenderer[] gems;
    [Tooltip("Where the gems are held, from the body: to the right (the other side to the left), and seen from the back")]
    public Transform inHand;
    public Transform onBack;
    [Tooltip("In pixels, from one gem to the next")]
    public Vector2 gap = new Vector2(0f, 7f);
    public GameObject sparkle;
    [Tooltip("Not seen on the ladder")]
    public GameObject shadow;

    private Vector3 feet;
    private int next;
    private int waited;
    private int count;
    private int stored;

    public void Hide()
    {
        foreach (SpriteRenderer gem in gems) gem.enabled = false;
        sparkle.SetActive(false);
        shadow.SetActive(false);
    }

    public void Restart()
    {
        Hide();
        feet = stops[0].place.localPosition;
        next = waited = count = stored = 0;
    }

    /// <param name="home">the place of the body when its feet are at the origin of the post</param>
    public void Tick(SpriteRenderer body, Vector3 home, RepaireCrew.Sheet sheet)
    {
        count++;
        Stop stop = stops[next];
        Vector3 way = stop.place.localPosition - feet;
        bool climbs = Mathf.Abs(way.y) > Mathf.Abs(way.x);
        bool moves = way.sqrMagnitude > 0f;
        int row = !moves || climbs ? RepaireCrew.Back : way.x > 0f ? RepaireCrew.Right : RepaireCrew.Left;
        if (moves) feet = Vector3.MoveTowards(feet, stop.place.localPosition, (climbs ? climbSpeed : walkSpeed) * Repaire.Pixel);

        body.transform.localPosition = home + Rounded(feet);
        body.sprite = sheet.Cell(row, !moves ? 1 : climbs ? count / 2 % 2 * 2 : steps[count / 2 % steps.Length]);
        shadow.SetActive(!moves || !climbs);
        sparkle.SetActive(false);
        Hold(row);
        if (moves) return;

        if (stop.act == Act.Take) Take(stop);
        else if (stop.act == Act.Store) Store(stop);
        if (++waited < stop.wait) return;
        if (stop.act == Act.Store) gems[stored++].enabled = false;
        waited = 0;
        next = (next + 1) % stops.Length;
        if (next == 0) stored = 0;
    }

    private void Hold(int row)
    {
        Vector3 hand = (row == RepaireCrew.Back ? onBack : inHand).localPosition;
        if (row == RepaireCrew.Left) hand.x = -hand.x;
        for (int i = stored; i < gems.Length; i++)
        {
            gems[i].transform.localPosition = hand + (Vector3)(gap * (i - stored)) * Repaire.Pixel;
        }
    }

    /// <summary>The gems leave the heap one after the other.</summary>
    private void Take(Stop stop)
    {
        int each = Mathf.Max(1, stop.wait / gems.Length);
        for (int i = 0; i < gems.Length; i++)
        {
            int age = waited - i * each;
            if (age < 0) continue;
            gems[i].enabled = true;
            if (age < reach) Between(gems[i], stop.shelf, 1f - age / (float)reach);
            if (age < 2) Shine(gems[i]);
        }
    }

    /// <summary>The next gem goes from the back to the shelf, shines there, and has its place when the character leaves.</summary>
    private void Store(Stop stop)
    {
        SpriteRenderer gem = gems[stored];
        Between(gem, stop.shelf, Mathf.Min(1f, waited / (float)reach));
        if (waited > reach && waited % 4 < 2) Shine(gem);
    }

    private static void Between(SpriteRenderer gem, Transform shelf, float along)
    {
        Transform moved = gem.transform;
        Vector3 there = moved.parent.InverseTransformPoint(shelf.position);
        moved.localPosition = Rounded(Vector3.Lerp(moved.localPosition, there, along));
    }

    private void Shine(SpriteRenderer gem)
    {
        sparkle.transform.position = gem.transform.position;
        sparkle.SetActive(true);
    }

    private static Vector3 Rounded(Vector3 position)
    {
        return new Vector3(Mathf.Round(position.x / Repaire.Pixel), Mathf.Round(position.y / Repaire.Pixel), 0f) * Repaire.Pixel;
    }
}
