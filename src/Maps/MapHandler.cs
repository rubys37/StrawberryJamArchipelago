using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Celeste.Mod.CollabUtils2.Triggers;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using Newtonsoft.Json;
namespace Celeste.Mod.SJArchipelago.Maps;


public class MapData
{
    public static Dictionary<long, string> DifficultyToDialog = new()
    {
        { 1, "SJArchipelago_beginner_green" },
        { 2, "SJArchipelago_beginner_yellow" },
        { 3, "SJArchipelago_beginner_red" },
        { 4, "SJArchipelago_intermediate_green" },
        { 5, "SJArchipelago_intermediate_yellow" },
        { 6, "SJArchipelago_intermediate_red" },
        { 7, "SJArchipelago_advanced_green" },
        { 8, "SJArchipelago_advanced_yellow" },
        { 9, "SJArchipelago_advanced_red" },
        { 10, "SJArchipelago_expert_green" },
        { 11, "SJArchipelago_expert_yellow" },
        { 12, "SJArchipelago_expert_red" },
        { 13, "SJArchipelago_grandmaster_green" },
        { 14, "SJArchipelago_grandmaster_yellow" },
        { 15, "SJArchipelago_grandmaster_red" },
        { 16, "SJArchipelago_grandmaster_cracked_red" }
    };

    public static Dictionary<long, string> DifficultyToLevelSet = new()
    {
        { 1, "1-Beginner" },
        { 2, "1-Beginner" },
        { 3, "1-Beginner" },
        { 4, "2-Intermediate" },
        { 5, "2-Intermediate" },
        { 6, "2-Intermediate" },
        { 7, "3-Advanced" },
        { 8, "3-Advanced" },
        { 9, "3-Advanced" },
        { 10, "4-Expert" },
        { 11, "4-Expert" },
        { 12, "4-Expert" },
        { 13, "5-Grandmaster" },
        { 14, "5-Grandmaster" },
        { 15, "5-Grandmaster" },
        { 16, "5-Grandmaster" }
    };
    
    private readonly Dictionary<string, object> mapData;

    public string SID => (string)mapData["Map SID"];
    public string Name => (string)mapData["Stylized Map Name"];
    public long Difficulty => (long)mapData["Difficulty"];
    public string DifficultyStr => DifficultyToDialog[Difficulty];
    public bool Heartside => (bool)mapData["Heartside"];
    public bool Lobby => (bool)mapData["Lobby"];
    public bool Gym => (bool)mapData["Gym"];
    public bool MainMap => (bool)mapData["Main Map"];
    public string ConnectingLobby => (string)mapData["Connecting Lobby"];

    public int LobbyNum
    {
        get
        {
            var lobbySID = MapHandler.MapNametoSID[ConnectingLobby];
            return MapHandler.LOBBY_SID_TO_INT_ID[lobbySID];
        }
    }

    public long RequiredHearts
    {
        get
        {
            if (!SJArchipelagoModule.SaveData.RequiredHearts.TryGetValue(LobbyNum, out var requiredHearts))
            {
                return -1;
            }

            return requiredHearts;
        }
    }

    public bool IsInLogic
    {
        get
        {
            if (MainMap)
            {
                return Difficulty <= MapHandler.GetUnlockedDifficulty();
            }

            if (Heartside)
            {
                // go my no key error checks
                
                if (!MapHandler.AcquiredHearts.TryGetValue(LobbyNum, out var currentHearts))
                {
                    return false;
                }
                    
                if (currentHearts >= RequiredHearts)
                {
                    return true;
                }

                return false;
            }

            return false;
        }
    }
    
    public MapData EntranceData
    {
        get
        {
            var mapping = SJArchipelagoModule.SaveData.MapSwapMappings.FirstOrDefault(kv => kv.Value == SID);
            if (string.IsNullOrEmpty(mapping.Key))
            {
                return this;
            }
            return MapHandler.MapData[mapping.Key];
        }
    }
    
    private MapData(Dictionary<string, object> mapData)
    {
        this.mapData = mapData;
    }

    public static Dictionary<string, MapData> FromMapData(Dictionary<string, Dictionary<string, object>> mapData)
    {
        Dictionary<string, MapData> newMapData = new();
        foreach (var mapRow in mapData)
        {
            newMapData[mapRow.Key] = new MapData(mapRow.Value);
        }

        return newMapData;
    }
}

public class MapHandler
{
    private static Dictionary<string, MapData> sidToMapData;
    public static Dictionary<string, MapData> MapData => sidToMapData;
    public static Dictionary<string, string> MapNametoSID = new();
    public static readonly Dictionary<string, int> LOBBY_SID_TO_INT_ID = new()
    {
        {"StrawberryJam2021/0-Lobbies/1-Beginner", 1},
        {"StrawberryJam2021/0-Lobbies/2-Intermediate", 2},
        {"StrawberryJam2021/0-Lobbies/3-Advanced", 3},
        {"StrawberryJam2021/0-Lobbies/4-Expert", 4},
        {"StrawberryJam2021/0-Lobbies/5-Grandmaster", 5}
    };
    public static readonly Dictionary<string, int> HEARTSIDES_ID_TO_INT_ID = new()
    {
        {"StrawberryJam2021/1-Beginner/ZZ-HeartSide", 1},
        {"StrawberryJam2021/2-Intermediate/ZZ-HeartSide", 2},
        {"StrawberryJam2021/3-Advanced/ZZ-HeartSide", 3},
        {"StrawberryJam2021/4-Expert/ZZ-HeartSide", 4},
        {"StrawberryJam2021/5-Grandmaster/ZZ-HeartSide", 5}
    };
    public static readonly Dictionary<int, string> INT_ID_TO_HEARTSIDE_SID = new()
    {
        {1, "StrawberryJam2021/1-Beginner/ZZ-HeartSide"},
        {2, "StrawberryJam2021/2-Intermediate/ZZ-HeartSide"},
        {3, "StrawberryJam2021/3-Advanced/ZZ-HeartSide"},
        {4, "StrawberryJam2021/4-Expert/ZZ-HeartSide"},
        {5, "StrawberryJam2021/5-Grandmaster/ZZ-HeartSide"}
    };

    public static Dictionary<int, int> AcquiredHearts 
    {
        get
        {
            if (SJArchipelagoModule.SaveData == null)
            {
                return new Dictionary<int, int>();
            }
            
            var idToHearts = new Dictionary<int, int>
            {
                { 1, SJArchipelagoModule.SaveData.BeginnerHearts },
                { 2, SJArchipelagoModule.SaveData.IntermediateHearts },
                { 3, SJArchipelagoModule.SaveData.AdvancedHearts },
                { 4, SJArchipelagoModule.SaveData.ExpertHearts },
                { 5, SJArchipelagoModule.SaveData.GrandmasterHearts }
            };
            return idToHearts;
        }
    }

    private static Hook getHeartGemHook;
    
    public static void Load()
    {
        Everest.Content.TryGet("StrawberryJamArchipelago:/ArchipelagoData/SJArchipelago_Tables - MapData.json", out var file);
        var jsonData = new StreamReader(file.Stream).ReadToEnd();
        var mapDataJson = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, object>>>(jsonData);
        sidToMapData = Maps.MapData.FromMapData(mapDataJson);
        foreach (var map in MapData)
        {
            MapNametoSID[map.Value.Name] = map.Key;
        }
        
        using (new DetourConfigContext(new DetourConfig("SJAP_MapRando")).Use())
        {
            On.Celeste.Trigger.ctor += ModTriggerCtor;
        }
        // hooking the HeartGems property to mod its getter.
        
        getHeartGemHook = new Hook(typeof(HeartGemDoor).GetProperty("HeartGems").GetMethod, ModHeartGate.OnGetCollectedHeartGems);
        On.Celeste.HeartGemDoor.ctor += ModHeartGate.OnHeartGateCtor;
    }

    public static void Unload()
    {
        On.Celeste.Trigger.ctor -= ModTriggerCtor;
        getHeartGemHook.Dispose();
        On.Celeste.HeartGemDoor.ctor -= ModHeartGate.OnHeartGateCtor;
    }
    
    // this could be done better but im not bothered rn because it works so therefore i dont touch
    // this handles both map locking and map swapping from chapter panel triggers
    private static void ModTriggerCtor(On.Celeste.Trigger.orig_ctor orig, Trigger self, EntityData data, Vector2 offset)
    {
        if (self is not ChapterPanelTrigger || !SJArchipelagoModule.SaveData.SJAPSaveFile)
        {
            orig(self, data, offset);
            return;
        }

        // some constructors kinda get cached, so we need to make sure to store the original map.
        if (data.Attr("orig_map") == "")
        {
            data.Values["orig_map"] = data.Attr("map");
        }
        var mapSid = data.Attr("orig_map");
        
        // elif chain my goat
        if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(mapSid))
        {
            data.Values["map"] = "SJArchipelago/Hidden/disabled";
        }
        
        else if (!SJArchipelagoModule.SaveData.UnlockedMapSIDs.Contains(mapSid))
        {
            data.Values["map"] = "SJArchipelago/Hidden/locked";
        }
        else
        {
            var mapping = GetMapSwapFromSIDLocation(mapSid);
            data.Values["map"] = mapping;
            data.Values["allowSaving"] = true;
        }
        orig(self, data, offset);
    }

    // i think the name of this doesnt do a good job explaining this.
    // it gets the map that is in place of the map SID that you pass in.
    public static string GetMapSwapFromSIDLocation(string sid)
    {
        if (SJArchipelagoModule.SaveData.MapSwapMappings.TryGetValue(sid, out var mapSwap))
        {
            return mapSwap;
        }
        return sid;
    }

    public static long GetNeededProgressiveDifficultiesFor(MapData mapData)
    {
        if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(mapData.SID))
        {
            return -1;
        }

        var difficulty = MapData[mapData.SID].Difficulty;
        return SJArchipelagoModule.SaveData.EnabledDifficulties.IndexOf(difficulty);
    }

    public static long GetUnlockedDifficulty()
    {
        var effectiveDifficulty = SJArchipelagoModule.SaveData.ProgressiveDifficulties;
        var enabledDifficultiesLength = SJArchipelagoModule.SaveData.EnabledDifficulties.Count;
        if (SJArchipelagoModule.SaveData.ProgressiveDifficulties >= enabledDifficultiesLength)
        {
            effectiveDifficulty = enabledDifficultiesLength - 1;
        }
        return SJArchipelagoModule.SaveData.EnabledDifficulties[effectiveDifficulty];
    }
    
    public static void MapUnlockHandler()
    {
        foreach (var item in MapData)
        {
            if (HEARTSIDES_ID_TO_INT_ID.ContainsKey(item.Key))
            {
                // Reach: SJ heartsides. Leave unlocking these to the Heartside Unlock Handler
                continue;
            }
            
            // Reach: SJ maps that are not heartsides
            if (item.Value.Difficulty > GetUnlockedDifficulty())
            {
                continue;
            }
            
            // Reach: SJ maps that are not heartsides, with a difficulty lower than unlocked difficulty.
            SJArchipelagoModule.SaveData.UnlockedMapSIDs.Add(item.Key);
        }
    }

    public static void HeartsideUnlockHandler()
    {
        var acquiredHeartsDict = new Dictionary<int, int> 
        {
            { 1, SJArchipelagoModule.SaveData.BeginnerHearts },
            { 2, SJArchipelagoModule.SaveData.IntermediateHearts },
            { 3, SJArchipelagoModule.SaveData.AdvancedHearts },
            { 4, SJArchipelagoModule.SaveData.ExpertHearts },
            { 5, SJArchipelagoModule.SaveData.GrandmasterHearts }
        };
        
        foreach (var item in acquiredHeartsDict)
        {
            if (!SJArchipelagoModule.SaveData.RequiredHearts.TryGetValue(item.Key, out var requiredHearts))
                continue;
            if (item.Value >= requiredHearts)
            {
                SJArchipelagoModule.SaveData.UnlockedMapSIDs.Add(INT_ID_TO_HEARTSIDE_SID[item.Key]);
            }
        }
    }

    private static class ModHeartGate
    {
        internal static int OnGetCollectedHeartGems(Func<HeartGemDoor, int> orig, HeartGemDoor self)
        {
            
            var areaSid = SaveData.Instance.CurrentSession_Safe.Area.SID;
            
            if (!LOBBY_SID_TO_INT_ID.TryGetValue(areaSid, out var lobbyNumber))
            {
                return orig(self);
            }
            
            // Reach: SJ Lobbies
            var heartsideSID = INT_ID_TO_HEARTSIDE_SID[lobbyNumber];
            var disabled = !SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(heartsideSID);
            if (disabled)
            {
                return 0;
            }
            
            // Reach: SJ Lobbies with enabled heartside
            var acquiredHeartsDict = new Dictionary<int, int>
            {
                { 1, SJArchipelagoModule.SaveData.BeginnerHearts },
                { 2, SJArchipelagoModule.SaveData.IntermediateHearts },
                { 3, SJArchipelagoModule.SaveData.AdvancedHearts },
                { 4, SJArchipelagoModule.SaveData.ExpertHearts },
                { 5, SJArchipelagoModule.SaveData.GrandmasterHearts }
            };
            var acquiredHearts = acquiredHeartsDict[lobbyNumber];
            return acquiredHearts;
            
        }

        internal static void OnHeartGateCtor(On.Celeste.HeartGemDoor.orig_ctor orig, HeartGemDoor self, EntityData data, Vector2 offset)
        {
            var areaSid = SaveData.Instance.CurrentSession_Safe.Area.SID;

            if (!LOBBY_SID_TO_INT_ID.TryGetValue(areaSid, out var lobbyNumber))
            {
                orig(self, data, offset);
                return;
            }

            if (SJArchipelagoModule.SaveData.RequiredHearts.TryGetValue(lobbyNumber, out var requiredHearts))
            {
                data.Values["requires"] = requiredHearts;
            }
                
            orig(self, data, offset);
        }
    }
}