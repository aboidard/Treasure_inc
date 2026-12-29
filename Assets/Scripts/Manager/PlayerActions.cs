/// <summary>What follows an action of the player that the server counts: for its quests, for the steps of its journals...</summary>
public static class PlayerActions
{
    /// <summary>The server has just counted something: what depends on it is read again, without the loading screen.</summary>
    public static void Counted()
    {
        QuestManager.Instance.Refresh();
        JournalManager.Instance.Refresh();
    }
}
