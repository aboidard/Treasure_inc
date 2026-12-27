using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// The floor each expedition under way has reached, kept on the device (PlayerPrefs) at the start of each floor: after
/// a restart the expedition goes on from there (see ExpeditionManager.RecoverLostExpeditions). What happens on the way
/// is not kept here: the server tells it again at login. Without this progress (another device, cleared data) the
/// expedition goes on from the floor it would have reached by itself.
/// </summary>
public static class ExpeditionProgress
{
    private const string PREF = "expeditions";

    public class Entry
    {
        public int floor;
        /// <summary>When this floor started, in ticks of the UTC clock of the device.</summary>
        public long startedAt;
        // what only the client knows of the expedition: its name, and the look of the place of an event
        public string name;
        public string location;
        public int level;
        public Biome? biome;
        /// <summary>The event of a raid; null for the others.</summary>
        public string eventCode;
    }

    /// <summary>The floor the expedition is on started at this time.</summary>
    public static void Save(Expedition expedition, DateTime startedAt)
    {
        if (string.IsNullOrEmpty(expedition.expeditionId)) return;
        Dictionary<string, Entry> all = Load();
        all[expedition.expeditionId] = new Entry
        {
            floor = expedition.currentFloor,
            startedAt = startedAt.Ticks,
            name = expedition.expeditionName,
            location = expedition.location != null ? expedition.location.name : null,
            level = expedition.location != null ? expedition.location.level : 1,
            biome = expedition.location != null ? expedition.location.biome : null,
            eventCode = expedition.eventCode
        };
        Write(all);
    }

    /// <summary>Null when nothing was kept for this expedition.</summary>
    public static Entry Get(string expeditionId)
    {
        return Load().TryGetValue(expeditionId, out Entry entry) ? entry : null;
    }

    /// <summary>Forgets the expeditions whose chest was opened: all but these.</summary>
    public static void KeepOnly(ICollection<string> expeditionIds)
    {
        Dictionary<string, Entry> all = Load();
        List<string> over = all.Keys.Where(id => !expeditionIds.Contains(id)).ToList();
        if (over.Count == 0) return;
        foreach (string id in over) all.Remove(id);
        Write(all);
    }

    private static Dictionary<string, Entry> Load()
    {
        try
        {
            return JsonConvert.DeserializeObject<Dictionary<string, Entry>>(PlayerPrefs.GetString(PlayerProfile.Key(PREF), ""))
                ?? new Dictionary<string, Entry>();
        }
        catch (JsonException e)
        {
            Debug.LogWarning("Progress of the expeditions not read : " + e.Message);
            return new Dictionary<string, Entry>();
        }
    }

    private static void Write(Dictionary<string, Entry> all)
    {
        PlayerPrefs.SetString(PlayerProfile.Key(PREF), JsonConvert.SerializeObject(all));
        // at once: on a phone the game is often killed without being told
        PlayerPrefs.Save();
    }
}
