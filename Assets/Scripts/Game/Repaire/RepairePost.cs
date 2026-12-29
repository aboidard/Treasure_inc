using UnityEngine;

/// <summary>
/// A place of the hideout and what is done there. The object is at the feet of the character; what goes with them (tool,
/// blanket, shadow...) is in "props" and is hidden while the post is free.
/// </summary>
public class RepairePost : RepaireMover
{
    public enum Pose
    {
        Front = 0,
        FacingLeft = 1,
        FacingRight = 2,
        /// <summary>Walks to "travel" and back.</summary>
        Walk = 3,
        Sleep = 4,
        /// <summary>Climbs by "travel", then starts again from below.</summary>
        Climb = 5,
        /// <summary>Walks behind a cart, pushed to "travel" and back.</summary>
        Push = 6,
    }

    private const int half = Repaire.Loop / 2;
    private static readonly int[] steps = { 0, 1, 2, 1 };

    public Pose pose;
    public SpriteRenderer body;
    [Tooltip("The light of the room on the character")]
    public Color light = Color.white;
    public GameObject[] props;
    [Tooltip("In pixels of the drawing: to the right, or up for who climbs")]
    public float travel;
    [Tooltip("The cart that is pushed; it stays when nobody does")]
    public Transform cart;
    [Tooltip("In pixels, between who pushes and the middle of the cart")]
    public float cartGap = 36f;
    [Tooltip("The part of the climb that is seen")]
    [Range(0f, 1f)] public float seen = 1f;
    [Tooltip("What is in the hand of who walks: it changes side with them")]
    public Transform held;
    [Tooltip("Where a character without a picture asleep stands instead, in pixels from the post")]
    public Vector2 standing;

    /// <summary>The number of the character; 0 while the post is free.</summary>
    public int Character { get; private set; }

    private RepaireCrew.Sheet sheet;
    private Vector3 bodyHome;
    private Vector3 cartHome;
    private Vector3 heldHome;
    private bool known;

    private void Remember()
    {
        if (known) return;
        known = true;
        bodyHome = body.transform.localPosition;
        if (cart != null) cartHome = cart.localPosition;
        if (held != null) heldHome = held.localPosition;
    }

    public void Clear()
    {
        Remember();
        Character = 0;
        sheet = null;
        body.enabled = false;
        foreach (GameObject prop in props) if (prop != null) prop.SetActive(false);
    }

    /// <param name="drawn">the sheet of the character; null: they stand there, seen from the front</param>
    public void Settle(int num, Sprite portrait, RepaireCrew.Sheet drawn)
    {
        Remember();
        Character = num;
        sheet = pose == Pose.Sleep && drawn != null && drawn.sleeper == null ? null : drawn;
        body.color = light;
        body.flipX = false;
        body.enabled = true;
        body.transform.localPosition = bodyHome;
        foreach (GameObject prop in props) if (prop != null) prop.SetActive(sheet != null);
        if (sheet == null)
        {
            body.sprite = portrait;
            Vector2 feet = pose == Pose.Sleep ? standing : Vector2.zero;
            // the feet are two pixels above the bottom of the picture
            float up = portrait.pivot.y / portrait.pixelsPerUnit - 2f * Repaire.Pixel;
            body.transform.localPosition = new Vector3(feet.x * Repaire.Pixel, feet.y * Repaire.Pixel + up, 0f);
            return;
        }
        switch (pose)
        {
            case Pose.Sleep: body.sprite = sheet.sleeper; break;
            case Pose.FacingLeft: body.sprite = sheet.Cell(RepaireCrew.Left, 1); break;
            case Pose.FacingRight: body.sprite = sheet.Cell(RepaireCrew.Right, 1); break;
            default: body.sprite = sheet.Cell(RepaireCrew.Front, 1); break;
        }
    }

    public override void Tick(int tick)
    {
        if (sheet == null) return;
        int step = steps[tick / 3 % steps.Length];
        bool going = tick < half;
        float along = (going ? tick : Repaire.Loop - tick) / (float)half;
        switch (pose)
        {
            case Pose.Walk:
                Move(Mathf.Round(travel * along), 0f);
                body.sprite = sheet.Cell(going ? RepaireCrew.Right : RepaireCrew.Left, step);
                if (held != null) held.localPosition = going ? heldHome : new Vector3(-heldHome.x, heldHome.y, heldHome.z);
                break;
            case Pose.Push:
                float middle = Mathf.Round(travel * along);
                if (cart != null) cart.localPosition = cartHome + new Vector3(middle * Repaire.Pixel, 0f, 0f);
                Move(middle + (going ? 0f : 2f * cartGap), 0f);
                body.sprite = sheet.Cell(going ? RepaireCrew.Right : RepaireCrew.Left, step);
                break;
            case Pose.Climb:
                float up = tick / (float)Repaire.Loop;
                body.enabled = up < seen;
                Move(0f, Mathf.Round(travel * up));
                body.sprite = sheet.Cell(RepaireCrew.Back, tick / 3 % 2 * 2);
                break;
        }
    }

    /// <summary>The character and their shadow, which is a child of the body.</summary>
    private void Move(float right, float up)
    {
        body.transform.localPosition = bodyHome + new Vector3(right * Repaire.Pixel, up * Repaire.Pixel, 0f);
    }
}
