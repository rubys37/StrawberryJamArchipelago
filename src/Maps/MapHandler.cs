using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
namespace Celeste.Mod.SJArchipelago.Maps;


public class MapData
{
    public static Dictionary<long, string> DifficultyToDifficultyStr = new()
    {
        { 1, "beginner_green" },
        { 2, "beginner_yellow" },
        { 3, "beginner_red" },
        { 4, "intermediate_green" },
        { 5, "intermediate_yellow" },
        { 6, "intermediate_red" },
        { 7, "advanced_green" },
        { 8, "advanced_yellow" },
        { 9, "advanced_red" },
        { 10, "expert_green" },
        { 11, "expert_yellow" },
        { 12, "expert_red" },
        { 13, "grandmaster_green" },
        { 14, "grandmaster_yellow" },
        { 15, "grandmaster_red" },
        { 16, "grandmaster_cracked_red" }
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
    
    private Dictionary<string, object> _MapData;

    public string SID => (string)_MapData["Map SID"];
    public string Name => (string)_MapData["Stylized Map Name"];
    public long Difficulty => (long)_MapData["Difficulty"];
    public string DifficultyStr => MapData.DifficultyToDifficultyStr[Difficulty];
    public bool Heartside => (bool)_MapData["Heartside"];
    public bool Lobby => (bool)_MapData["Lobby"];
    public bool Gym => (bool)_MapData["Gym"];
    public bool MainMap => (bool)_MapData["Main Map"];
    public string ConnectingLobby => (string)_MapData["Connecting Lobby"];
    
    private MapData(Dictionary<string, object> mapData)
    {
        _MapData = mapData;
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
    private static Dictionary<string, MapData> _SIDToMapData;
    public static Dictionary<string, MapData> MapData => _SIDToMapData;
    public static Dictionary<string, string> MapNametoSID = new();
    public static void Load()
    {
        Everest.Content.TryGet("StrawberryJamArchipelago:/ArchipelagoData/SJArchipelago_Tables - MapData.json", out var file);
        var jsonData = new StreamReader(file.Stream).ReadToEnd();
        var mapDataJson = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, object>>>(jsonData);
        _SIDToMapData = Maps.MapData.FromMapData(mapDataJson);
        foreach (var map in MapData)
        {
            MapNametoSID[map.Value.Name] = map.Key;
        }
    }

    public static void Unload()
    {
        
    }
}