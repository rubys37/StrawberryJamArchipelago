using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Archipelago.MultiClient.Net.Exceptions;
using Newtonsoft.Json;
using Celeste.Mod.SJArchipelago.Archipelago;
using Celeste.Mod.SJArchipelago.MapMods;

namespace Celeste.Mod.SJArchipelago.Locations;

internal class LocationHandler
{
    private static Dictionary<string, Dictionary<string, object>> _LocationToLocationData;
    
    public static Dictionary<string, Dictionary<string, object>> LocationData
    {
        get => _LocationToLocationData;
    }

    public enum LocationStatus
    {
        Disabled,
        OutOfLogic,
        InLogic,
        Checked
    }
    
    public static void Load()
    {
        Everest.Content.TryGet("StrawberryJamArchipelago:/ArchipelagoData/SJArchipelago_Tables - LocationData.json", out var locationFile);
        var locationJsonData = new StreamReader(locationFile.Stream).ReadToEnd();
        _LocationToLocationData = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, object>>>(locationJsonData);
    }

    public static bool TrySendLocation(string[] entitySIDs)
    {
        HashSet<long> apWorldIDs = new HashSet<long>();
        
        Logger.Debug("SJAP", $"Location(s) {entitySIDs} completed. Attempting to send...");

        foreach (var entitySID in entitySIDs)
        {
            if (!_LocationToLocationData.TryGetValue(entitySID, out var locationData))
            {
                continue;
            }

            var apWorldID = (long)locationData["APWorld ID"];

            if (!TryAddLocationToSaveData(apWorldID))
            {
                Logger.Log(LogLevel.Debug, "SJAP", $"Location {entitySID}: {apWorldID} already completed!");
            }

            apWorldIDs.Add(apWorldID);
        }

        Logger.Log(LogLevel.Debug, "SJAP", $"Attempting to complete locations {entitySIDs}");
        try
        {
            SendLocation(apWorldIDs.ToArray());
        }
        catch (ArchipelagoSocketClosedException)
        {
            Logger.Log(LogLevel.Warn, "SJAP", $"Cannot send location {entitySIDs}: connection not established. This location will be sent on next login.");
            return false;
        }
        catch (NullReferenceException)
        {
            Logger.Log(LogLevel.Warn, "SJAP", $"Cannot send location {entitySIDs}: connection not established, APSession never established. This location will be sent on next login.");
            return false;
        }

        return true;
    }

    public static long IsLocationInAPWorld(string locationSID)
    {
        if (!_LocationToLocationData.TryGetValue(locationSID, out var locationData))
        {
            return -1;
        }

        var apWorldID = (long)locationData["APWorld ID"];
        return APClient.IsValidLocation(apWorldID) ? apWorldID : -1;
    }
    
    
    private static void SendLocation(long[] apWorldID)
    {
        try
        {
            APClient.CompleteLocation(apWorldID);
        }
        catch (ArchipelagoSocketClosedException)
        {
            // connection is down. do something idk
            // TODO - do something idk
        }
    }

    private static bool TryAddLocationToSaveData(long apWorldID)
    {
        var added = SJArchipelagoModule.SaveData.CheckedLocations.Add(apWorldID);
        return added;
    }

    public static bool CheckGoalConditionComplete()
    {
        var goalAreas = SJArchipelagoModule.SaveData.GoalMaps;
        List<long> goalAreaIDs = new List<long>();
        
        
        
        foreach (var goalArea in goalAreas)
        {
            var clearLocation = goalArea + "=^.^=complete";
            if (!_LocationToLocationData.TryGetValue(clearLocation, out var locationData))
            {
                throw new NullReferenceException("Goal condition not found in locations. Contact ruby ASAP.");
            }
            var apWorldID = (long)locationData["APWorld ID"];
            goalAreaIDs.Add(apWorldID);
        }

        if (APClient.CheckLocationsComplete(goalAreaIDs.ToArray()))
        {
            Logger.Info("SJAP", $"Detected goal condition complete with IDs {goalAreaIDs}. Attempting to complete goal...");
            APClient.CompleteGoal();
            return true;
        }

        return false;
    }

    public static void SendConnectingLobbyLocations(string areaSID)
    {
        var mapData = MapEntranceMod.MapData[areaSID];
        var connectingLobby = (string)mapData["Connecting Lobby"];
        HashSet<string> locations = new HashSet<string>();
        var mapSIDtoEntranceSID = new Dictionary<string, string>();
        foreach (var mapMapping in SJArchipelagoModule.SaveData.MapSwapMappings)
        {
            mapSIDtoEntranceSID[mapMapping.Value] = mapMapping.Key;
        }
        foreach (var location in _LocationToLocationData.Values) {
            var mapSID = ((string)location["Location ID"]).Split("=^.^=")[0];
            if (!mapSIDtoEntranceSID.TryGetValue(mapSID, out var entranceSID))
            {
                entranceSID = mapSID;
            }

            var entranceLobby = MapEntranceMod.MapData[entranceSID]["Connecting Lobby"];
            if (connectingLobby == (string)entranceLobby)
            {
                locations.Add((string)location["Location ID"]);
            }
        }
        TrySendLocation(locations.ToArray());
    }
}