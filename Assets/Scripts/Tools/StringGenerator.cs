using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Random names of expeditions, in the language of the game: a noun ("expedition.noun.*", "*.f" when feminine in French)
/// and an adjective agreeing with it ("expedition.adj.*", the feminine in "*.f"), both in strings.csv, put in the order of
/// the language (key "expedition.name"). See L.Agreed for a language with its own genders.
/// </summary>
public static class StringGenerator
{
    private const string FEMININE = ".f";

    public static string ExpeditionNameGenerator()
    {
        string noun = Pick(L.Keys("expedition.noun."));
        List<string> adjectives = L.Keys("expedition.adj.").FindAll(key => !key.EndsWith(FEMININE));
        string adjective = Pick(adjectives);
        if (noun.EndsWith(FEMININE) && L.Keys(adjective + FEMININE).Contains(adjective + FEMININE)) adjective += FEMININE;
        return L.Capitalized(L.Agreed("expedition.name", noun, adjective));
    }

    private static string Pick(List<string> keys) => keys[Random.Range(0, keys.Count)];
}
