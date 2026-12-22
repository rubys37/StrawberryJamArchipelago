using System.Collections.Generic;
using System.Linq;
using Celeste.Mod.SJArchipelago.Maps;

namespace Celeste.Mod.SJArchipelago;

public class SJArchipelagoModuleSaveData : EverestModuleSaveData
{
    public bool SJAPSaveFile { get; set; } = false;
    public string ConnectionData { get; set; }
    
    public int Strawberries { get; set; } = 0;
    public int BeginnerHearts { get; set; } = 0;
    public int IntermediateHearts { get; set; } = 0;
    public int AdvancedHearts { get; set; } = 0;
    public int ExpertHearts { get; set; } = 0;
    public int GrandmasterHearts { get; set; } = 0;

    public long MapProgressionType { get; set; } = 0;
    public long Catsanity { get; set; } = 0;
    public long Silversanity { get; set; } = 0;
    public long Goldensanity { get; set; } = 0;
    public long Gymsanity { get; set; } = 0;
    

    public long CollectOnHeartsideComplete { get; set; } = 0;
    
    public Dictionary<long, long> RequiredHearts { get; set; } = new();
    public HashSet<string> UnlockedMapSIDs { get; set; } = new();
    public HashSet<string> AllowedMapSIDs { get; set; } = new()
    {
        "StrawberryJam2021/0-Lobbies/0-Prologue"
    };
    public Dictionary<string, string> MapSwapMappings { get; set; } = new();
    public int ProgressiveDifficulties { get; set; }
    public List<long> EnabledDifficulties { get; set; } = new();
    public int ProgressiveLobbies { get; set; } = 0;
    public HashSet<long> ValidLocations { get; set; } = new();
    public HashSet<long> UnlockedInteractables { get; set; } = new();
    public HashSet<long> UnrandomizedInteractables { get; set; } = new();
    public HashSet<long> CheckedLocations { get; set; } = new();
    public HashSet<string> GoalMaps { get; set; } = new();

    public List<long> GetEnabledLobbyNumList()
    {
        List<long> enabledLobbies = new List<long>();
        foreach (var difficulty in EnabledDifficulties)
        {
            if (!Maps.MapData.DifficultyToLevelSet.TryGetValue(difficulty, out var lobby))
            {
                continue;
            }

            if (!long.TryParse(lobby[..1], out var lobbyNum))
            {
                continue;
            }

            if (enabledLobbies.Contains(lobbyNum))
            {
                enabledLobbies.Add(lobbyNum);
            }
        }

        return enabledLobbies;
    }
    
    public long GetUnlockedDifficulty()
    {
        if (MapProgressionType == 0)
        {
            var effectiveDifficulty = ProgressiveDifficulties;
            var enabledDifficultiesLength = EnabledDifficulties.Count;
            if (ProgressiveDifficulties >= enabledDifficultiesLength)
            {
                effectiveDifficulty = enabledDifficultiesLength - 1;
            }
            return EnabledDifficulties[effectiveDifficulty];
        }

        if (MapProgressionType == 1)
        {
            var enabledLobbies = new List<long>();
            var lobbyToDifficulty = new Dictionary<long, List<long>>
            {
                { 1, new List<long>{1, 2, 3} },
                { 2, new List<long>{4, 5, 6} },
                { 3, new List<long>{7, 8, 9} },
                { 4, new List<long>{10, 11, 12} },
                { 5, new List<long>{13, 14, 15, 16} },
            };
            foreach (var kv in lobbyToDifficulty)
            {
                foreach (var difficulty in EnabledDifficulties)
                {
                    if (kv.Value.Contains(difficulty))
                    {
                        enabledLobbies.Add(kv.Key);
                        break;
                    }
                }
            }
            var effectiveLobby = ProgressiveLobbies;
            var enabledLobbiesLength = enabledLobbies.Count;
            if (ProgressiveLobbies >= enabledLobbiesLength)
            {
                effectiveLobby = enabledLobbiesLength - 1;
            }

            var highestUnlockedLobby = enabledLobbies[effectiveLobby];
            var highestUnlockedDifficulty = lobbyToDifficulty[highestUnlockedLobby].Max();
            return highestUnlockedDifficulty;
        }
        // in this instance, there is no progression so we just return max.
        return 16;
    }
}

