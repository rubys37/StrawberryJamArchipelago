using FMOD;
using System.Collections.Generic;
using System.Linq;
using YamlDotNet.Serialization;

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
    public HashSet<long> ValidLocations { get; set; } = new();
    public HashSet<long> UnlockedInteractables { get; set; } = new();
    public HashSet<long> UnrandomizedInteractables { get; set; } = new();
    public HashSet<long> CheckedLocations { get; set; } = new();
    public HashSet<string> GoalMaps { get; set; } = new();
}

