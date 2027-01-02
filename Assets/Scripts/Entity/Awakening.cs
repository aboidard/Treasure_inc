using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The stars of a character, lit by its duplicates. The server computes them from the tiers of the character: the client
/// only shows them. A server older than the stars sends none of this (HasStars is false): the client shows none.
/// </summary>
[System.Serializable]
public class Awakening
{
    /// <summary>The stars lit; null from an older server.</summary>
    public int? stars { get; set; }
    /// <summary>The duplicates each star takes, the first star first; empty for a character its duplicates bring nothing to.</summary>
    public List<int> starsAt { get; set; }
    /// <summary>The duplicates missing for the next star; null when they are all lit.</summary>
    public int? nextStarIn { get; set; }

    /// <summary>How many stars the character can have.</summary>
    public int MaxStars => starsAt?.Count ?? 0;
    public bool HasStars => stars.HasValue && MaxStars > 0;
    /// <summary>Every star is lit: the final awakening, which gives the gold frame.</summary>
    public bool IsAwakened => HasStars && stars.Value >= MaxStars;

    /// <summary>"Encore 2 doublons avant la 2e étoile"; null when there is no next star.</summary>
    public string NextStarText => !HasStars || IsAwakened || !nextStarIn.HasValue ? null
        : L.F(L.Plural("awakening.next", nextStarIn.Value), nextStarIn.Value, StarName(stars.Value + 1));

    /// <summary>"1re étoile".</summary>
    public static string StarName(int star) => L.T("awakening.star." + star);

    /// <summary>One line per star: the duplicates it takes, and what the character gets until there.</summary>
    public string Describe(List<TierAPI> tiers)
    {
        List<string> lines = new List<string>();
        int before = 0;
        for (int i = 0; i < MaxStars; i++)
        {
            int from = before, to = starsAt[i];
            before = to;
            // the tiers between two stars are given with the star that follows them; the same gain is written once
            string gains = string.Join(", ", (tiers ?? new List<TierAPI>())
                .Where(tier => tier.duplicates > from && tier.duplicates <= to).OrderBy(tier => tier.duplicates)
                .GroupBy(tier => tier.Describe())
                .Select(same => same.Count() == 1 && same.First().duplicates == to ? same.Key
                    : same.Key + " (" + L.F("awakening.at", string.Join(", ", same.Select(tier => tier.duplicates))) + ")"));
            bool lit = i < stars;
            lines.Add("<color=" + UISkin.Hex(lit ? UISkins.Current.good : UISkins.Current.textSecondary) + ">"
                + StarName(i + 1) + " (" + L.N("count.duplicate", to) + ")" + L.Colon + gains + "</color>");
        }
        return string.Join("\n", lines);
    }
}
