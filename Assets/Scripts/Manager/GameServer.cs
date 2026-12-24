/// <summary>
/// The server the game plays on: production, or DEV for the version under internal test on the Play Store. The same
/// build is promoted from the internal test to the open one, so the choice is not in the build: at each start the main
/// menu reads the healthcheck of production, whose testClientVersion (set from Maestro) names the version sent to DEV.
/// In the editor, always the local server.
/// </summary>
public static class GameServer
{
    /// <summary>Suffix of the keys kept on the device for DEV: the account of production is left as it is.</summary>
    public const string DevProfile = "dev";

#if UNITY_EDITOR
    public const string MainApiUrl = "http://127.0.0.1:8081";
#else
    public const string MainApiUrl = "https://api.treasure-inc.fr";
#endif
    private const string DevApiUrl = "https://api.dev.treasure-inc.fr";

    public static bool IsDev { get; private set; }

    public static string ApiUrl => IsDev ? DevApiUrl : MainApiUrl;

    public static string SiteUrl => IsDev ? "https://www.dev.treasure-inc.fr" : "https://www.treasure-inc.fr";

    /// <summary>Chooses the server from the healthcheck of production (MainApiUrl).</summary>
    public static void Choose(ServerInfos production)
    {
#if !UNITY_EDITOR
        IsDev = IsUnderTest(UnityEngine.Application.version, production.testClientVersion);
#endif
    }

    /// <summary>Exactly the version under test: the older and newer ones stay in production.</summary>
    public static bool IsUnderTest(string version, string testClientVersion) =>
        !string.IsNullOrEmpty(testClientVersion) && ServerInfos.CompareVersions(version, testClientVersion) == 0;
}
