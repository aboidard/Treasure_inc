using System;
using UnityEngine;

/// <summary>
/// The round of who arranges the cabinet of the showcase: gems of the treasure room go in their pocket, then in its
/// drawers, and others come back from there. The stops are objects of the prefab, at the feet of the character, each one
/// straight above or beside the one before; after the last one the round starts again. It is longer than Repaire.Loop, so
/// it counts its own ticks.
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
        [Tooltip("In ticks, turned towards the wall, before the first gem and after the last one")]
        public int wait = 3;
        [Tooltip("Taken or stored one after the other. Each one is laid out where it lies; behind the character, it is in the pocket")]
        public SpriteRenderer[] gems;
        [Tooltip("The front of the drawer, pulled during the stop; its parent is hidden when it is closed")]
        public Transform drawer;
        [NonSerialized] public Vector3[] lies;
    }

    /// <summary>In ticks: a gem moves, and shines where it lies (or goes in or out of the drawer).</summary>
    private const int move = 6;
    private const int shine = 3;
    private static readonly int[] steps = { 0, 1, 2, 1 };

    public Stop[] stops;
    [Header("In pixels of the drawing, per tick")]
    public float walkSpeed = 2f;
    public float climbSpeed = 6f;

    [Tooltip("From the body; hidden by it")]
    public Transform pocket;
    [Tooltip("In pixels, how high a gem flies on its way")]
    public float arc = 14f;
    [Tooltip("In pixels, how far a drawer is pulled")]
    public float pull = 8f;
    [Tooltip("In pixels, how high a gem is shown above where it lies in a drawer")]
    public float lift = 24f;
    public GameObject sparkle;
    [Tooltip("Not seen on the ladder")]
    public GameObject shadow;

    private Vector3 feet;
    private int next;
    private int waited;
    private int count;

    public void Hide()
    {
        foreach (Stop stop in stops) Leave(stop);
        shadow.SetActive(false);
    }

    private void Leave(Stop stop)
    {
        foreach (SpriteRenderer gem in stop.gems) gem.enabled = false;
        if (stop.drawer != null) stop.drawer.parent.gameObject.SetActive(false);
        sparkle.SetActive(false);
    }

    public void Restart()
    {
        Hide();
        feet = stops[0].place.localPosition;
        next = waited = count = 0;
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
        body.sprite = sheet.Cell(row, !moves ? 1 : climbs ? count / 2 % 2 * 2 : steps[count / 3 % steps.Length]);
        shadow.SetActive(!moves || !climbs);
        if (moves) return;

        int length = 2 * stop.wait + stop.gems.Length * (move + shine);
        if (waited < length)
        {
            Handle(stop, body.transform.localPosition + pocket.localPosition, length);
            waited++;
            return;
        }
        Leave(stop);
        waited = 0;
        next = (next + 1) % stops.Length;
    }

    private void Handle(Stop stop, Vector3 inPocket, int length)
    {
        if (stop.drawer != null)
        {
            // half pulled at first and at last
            bool half = waited == 0 || waited == length - 1;
            stop.drawer.parent.gameObject.SetActive(true);
            stop.drawer.localPosition = Vector3.down * Mathf.Round(half ? pull / 2f : pull) * Repaire.Pixel;
        }
        if (stop.lies == null) stop.lies = Array.ConvertAll(stop.gems, gem => gem.transform.localPosition);
        sparkle.SetActive(false);
        for (int i = 0; i < stop.gems.Length; i++)
        {
            int age = waited - stop.wait - i * (move + shine);
            bool on = age >= 0 && age < move + shine;
            SpriteRenderer gem = stop.gems[i];
            gem.enabled = on;
            if (!on) continue;
            bool takes = stop.act == Act.Take;
            // from where it lies (0) to the pocket (1)
            float along = Mathf.Clamp01((takes ? age - shine + 1 : move - 1 - age) / (float)move);
            Vector3 shown = stop.lies[i];
            // straight up out of the drawer, or down into it
            int up = takes ? age : move + shine - 1 - age;
            if (stop.drawer != null) shown.y += lift * Mathf.Min(1f, up / (shine - 1f)) * Repaire.Pixel;
            Vector3 flight = Vector3.Lerp(shown, inPocket, along);
            flight.y += 4f * arc * along * (1f - along) * Repaire.Pixel;
            gem.transform.localPosition = Rounded(flight);
            // nothing shines in a drawer
            if (along > 0f || (stop.drawer != null && up < shine - 1)) continue;
            sparkle.transform.position = gem.transform.position;
            sparkle.SetActive(true);
        }
    }

    private static Vector3 Rounded(Vector3 position)
    {
        return new Vector3(Mathf.Round(position.x / Repaire.Pixel), Mathf.Round(position.y / Repaire.Pixel), 0f) * Repaire.Pixel;
    }
}
