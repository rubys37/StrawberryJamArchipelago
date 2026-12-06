using System;
using System.Collections.Generic;
using System.IO;
using Archipelago.MultiClient.Net.Exceptions;
using Newtonsoft.Json;
using Celeste.Mod.SJArchipelago.Archipelago;

namespace Celeste.Mod.SJArchipelago.Locations;

internal class LocationHandler
{
    private static Dictionary<string, long> LocationToAPWorldID;
    public static void Load()
    {
        Everest.Content.TryGet("StrawberryJamArchipelago:/ArchipelagoData/SJArchipelago_Tables - SID_to_APworldID.json", out var file);
        var jsonData = new StreamReader(file.Stream).ReadToEnd();
        LocationToAPWorldID = JsonConvert.DeserializeObject<Dictionary<string, long>>(jsonData);
    }

    public static bool TrySendLocation(string entitySid)
    {
        if (!LocationToAPWorldID.TryGetValue(entitySid, out var apWorldID))
        {
            return false;
        }

        if (!TryAddLocationToSaveData(apWorldID))
        {
            Logger.Log(LogLevel.Debug, "SJAP", $"Location {entitySid}: {apWorldID} already completed!");
        }
        
        Logger.Log(LogLevel.Debug, "SJAP", $"Attempting to complete location {entitySid}: {apWorldID}");
        try
        {
            SendLocation(apWorldID);
        }
        catch (ArchipelagoSocketClosedException)
        {
            Logger.Log(LogLevel.Warn, "SJAP", $"Cannot send location {entitySid}: connection not established. This location will be sent on next login.");
        }
        catch (NullReferenceException)
        {
            Logger.Log(LogLevel.Warn, "SJAP", $"Cannot send location {entitySid}: connection not established, APSession never established. This location will be sent on next login.");
        }

        return true;
    }
    
    private static void SendLocation(long apWorldID)
    {
        try
        {
            APClient.CompleteLocation([apWorldID]);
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
            if (!LocationToAPWorldID.TryGetValue(clearLocation, out var apWorldID))
            {
                throw new NullReferenceException("Goal condition not found in locations. Contact ruby ASAP.");
            }
            goalAreaIDs.Add(apWorldID);
        }

        if (APClient.CheckLocationsComplete(goalAreaIDs.ToArray()))
        {
            APClient.CompleteGoal();
            return true;
        }

        return false;
    }
}