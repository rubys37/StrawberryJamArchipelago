using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Archipelago.MultiClient.Net.Exceptions;
using Newtonsoft.Json;
using Celeste.Mod.SJArchipelago.Archipelago;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Maps;
using Newtonsoft.Json.Linq;

namespace Celeste.Mod.SJArchipelago.Locations;

using MapData = SJArchipelago.Maps.MapData;

// im discovering very quickly that i need a location data class,
// but i cant be bothered to serialize everything so really its just a class of properties
// hopefully this makes it easier for future me to transition 
// (over to using full objects with actual instance data other than a dictionary)
// and also transition irl
// im already going :3:3:3

public class LocationData
{
    private readonly Dictionary<string, object> locationData;
    
    public string SID => (string)locationData["Location ID"];
    public string Name => (string)locationData["Location Name"];
    public string MapName => (string)locationData["Map Name"];
    public string MapSID => (string)locationData["Map SID"];
    public MapData MapData => (MapData)locationData["Map Data"];
    public long APWorldID => (long)locationData["APWorld ID"];
    public bool Berry => (bool)locationData["Berry"];
    public long Silver => (long)locationData["Silver"];
    public long Golden => (long)locationData["Golden"];
    public bool Clear => (bool)locationData["Clear"];
    public long Cat => (long)locationData["Cat"];
    public bool Gym => (bool)locationData["Gym"];
    public List<string> Logic => (List<string>)locationData["Logic"];
    public bool IsInLogic => ItemHandler.IsInLogic(Logic) && (MapData.EntranceData.IsInLogic || MapData.Lobby);
    public LocationStatus Status
    {
        get
        {
            if (SJArchipelagoModule.SaveData == null || !SJArchipelagoModule.SaveData.SJAPSaveFile)
            {
                return LocationStatus.Unavailable;
            }

            if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(MapSID) || !SJArchipelagoModule.SaveData.ValidLocations.Contains(APWorldID))
            {
                return LocationStatus.Disabled;
            }

            if (SJArchipelagoModule.SaveData.CheckedLocations.Contains(APWorldID))
            {
                return LocationStatus.Checked;
            }

            if (IsInLogic)
            {
                // genuinely, this is the stupidest bugfix ever, but i need people to stop complaining about it while im away, so WHATEVER.
                // TODO: fix this genuine stupidity.
                if (APWorldID == 1002 && !MapHandler.MapData["StrawberryJam2021/1-Beginner/ZZ-HeartSide"].IsInLogic)
                {
                    return LocationStatus.OutOfLogic;
                }
                return LocationStatus.InLogic;
            }
            
            else
            {
                return LocationStatus.OutOfLogic;
            }
        }
    }

    public long BerryNumber
    {
        get
        {
            if (!Berry)
            {
                return -1;
            }
            if (!long.TryParse(Name.LastOrDefault().ToString(), out var num))
            {
                return -1;
            }

            return num;
        }
    }


    private LocationData(Dictionary<string, object> locationData)
    {
        this.locationData = locationData;
        if (!locationData.TryGetValue("Logic", out var logic))
        {
            locationData["Logic"] = new List<string>();
        }
        else
        {
            locationData["Logic"] = ((JArray)logic).ToObject<List<string>>();
        }

        var mapSID = ((string)locationData["Location ID"]).Split("=^.^=").FirstOrDefault();
        locationData["Map SID"] = mapSID;
        locationData["Map Data"] = MapHandler.MapData.GetValueOrDefault(mapSID);
    }

    public static Dictionary<string, LocationData> FromLocationData(Dictionary<string, Dictionary<string, object>> locationData)
    {
        Dictionary<string, LocationData> newLocationData = new();
        foreach (var locationRow in locationData)
        {
            newLocationData[locationRow.Key] = new LocationData(locationRow.Value);
        }

        return newLocationData;
    }
}

public enum LocationStatus
{
    Unavailable,
    Disabled,
    OutOfLogic,
    InLogic,
    Checked
}

internal class LocationHandler
{
    private static Dictionary<string, LocationData> sidToLocationData;
    public static Dictionary<string, LocationData> LocationData => sidToLocationData;
    
    
    public static void Load()
    {
        Everest.Content.TryGet("StrawberryJamArchipelago:/ArchipelagoData/SJArchipelago_Tables - LocationData.json", out var locationFile);
        var locationJsonData = new StreamReader(locationFile.Stream).ReadToEnd();
        var locationDataJson = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, object>>>(locationJsonData);
        sidToLocationData = Locations.LocationData.FromLocationData(locationDataJson);
    }

    public static void Unload() {}


    public static bool IsValidLocation(long apWorldID)
    {
        if (SJArchipelagoModule.SaveData.ValidLocations != null)
        {
            return SJArchipelagoModule.SaveData.ValidLocations.Contains(apWorldID);
        }

        return false;
    }
    
    
    public static bool TrySendLocation(string[] entitySIDs)
    {
        HashSet<long> apWorldIDs = new HashSet<long>();
        
        Logger.Debug("SJAP", $"Location(s) {entitySIDs} completed. Attempting to send...");

        foreach (var entitySID in entitySIDs)
        {
            if (!LocationData.TryGetValue(entitySID, out var locationData))
            {
                continue;
            }

            var apWorldID = locationData.APWorldID;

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
        if (!LocationData.TryGetValue(locationSID, out var locationData))
        {
            return -1;
        }

        var apWorldID = locationData.APWorldID;
        return IsValidLocation(apWorldID) ? apWorldID : -1;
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
            if (!LocationData.TryGetValue(clearLocation, out var locationData))
            {
                throw new NullReferenceException("Goal condition not found in locations. Contact ruby ASAP.");
            }
            var apWorldID = locationData.APWorldID;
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
        var mapData = MapHandler.MapData[areaSID];
        var connectingLobby = mapData.ConnectingLobby;
        HashSet<string> locations = new HashSet<string>();
        var mapSIDtoEntranceSID = new Dictionary<string, string>();
        foreach (var mapMapping in SJArchipelagoModule.SaveData.MapSwapMappings)
        {
            mapSIDtoEntranceSID[mapMapping.Value] = mapMapping.Key;
        }
        foreach (var location in LocationData.Values) {
            var mapSID = location.SID.Split("=^.^=")[0];
            if (!mapSIDtoEntranceSID.TryGetValue(mapSID, out var entranceSID))
            {
                entranceSID = mapSID;
            }

            var entranceLobby = MapHandler.MapData[entranceSID].ConnectingLobby;
            if (connectingLobby == entranceLobby)
            {
                locations.Add(location.SID);
            }
        }
        TrySendLocation(locations.ToArray());
    }
}