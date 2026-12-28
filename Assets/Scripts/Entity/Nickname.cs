using Newtonsoft.Json;

/// <summary>
/// The nickname of the player, drawn by the server. It is a key of two words of strings.csv ("comtesse.radis", for
/// "nickname.title.comtesse" and "nickname.word.radis"), followed by a number when others have it ("comtesse.radis.2").
/// </summary>
public static class Nickname
{
    /// <summary>The key of the nickname; null from an older server.</summary>
    public static string Current { get; private set; }
    /// <summary>The key of the one just drawn, until the player takes it or not; null when none.</summary>
    public static string Proposal { get; private set; }
    public static int ChangesLeft { get; private set; }

    public static void Apply(NicknameAPI received)
    {
        Current = received.nickname;
        Proposal = received.nicknameProposal;
        ChangesLeft = received.nicknameChangesLeft;
    }

    /// <summary>
    /// A nickname in the language of the game, "Comtesse Radis 2"; a neutral name when there is none or when this client
    /// does not know its words, never the key.
    /// </summary>
    public static string Display(string key)
    {
        string[] parts = (key ?? "").Split('.');
        string title = parts.Length < 2 ? "" : L.T("nickname.title." + parts[0], "");
        string word = parts.Length < 2 ? "" : L.T("nickname.word." + parts[1], "");
        if (title.Length == 0 || word.Length == 0) return L.T("nickname.unknown");
        bool numbered = parts.Length > 2 && int.TryParse(parts[2], out _);
        return title + " " + word + (numbered ? " " + parts[2] : "");
    }
}

/// <summary>The nickname as the server sends it, with the user at login and alone after a change.</summary>
[System.Serializable]
public class NicknameAPI
{
    public string nickname { get; set; }
    public int nicknameChangesLeft { get; set; }
    public string nicknameProposal { get; set; }

    public static NicknameAPI Parse(string json) => JsonConvert.DeserializeObject<NicknameAPI>(json);
}
