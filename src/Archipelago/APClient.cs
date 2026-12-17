using System;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;

using System.Collections.Generic;
using System.Threading.Tasks;
using Celeste.Mod.SJArchipelago.Items;
using Newtonsoft.Json;

using Celeste.Mod.SJArchipelago.MapMods;
using Mono.Collections.Generic;
using Newtonsoft.Json.Linq;


namespace Celeste.Mod.SJArchipelago.Archipelago;

public class APConnData
{
    public const string Game = "Strawberry Jam";
    public string Uri;
    public string SlotName;
    public string Password;

    public string RoomId;
    public Dictionary<string, object> SlotData;
    
    public APConnData(string uri, string slotName, string password)
    {
        Uri = uri;
        SlotName = slotName;
        Password = password;
    }
    
    public static APConnData FromJson(string json)
    {
        return JsonConvert.DeserializeObject<APConnData>(json);
    }

    public void SetupSessionData(Dictionary<string, object> roomSlotData, string roomId)
    {
        SlotData = roomSlotData;
        RoomId = roomId;
    }
    
    public override string ToString()
    {
        return JsonConvert.SerializeObject(this);
    }
}

public static class APClient
{
    private static ArchipelagoSession APSession;
    private static APConnData connData;
    private static System.Collections.ObjectModel.ReadOnlyCollection<long> ValidLocations;
    
    public static bool Connected
    {
        get
        {
            if (APSession == null)
            {
                return false;
            }

            return APSession.Socket.Connected;
        }
    }

    public static string RoomID
    {
        get
        {
            if (!Connected)
            {
                return "";
            }

            return connData.RoomId;
        }
    }
    
    public static string UUID
    {
        get
        {
            if (!Connected)
            {
                return "";
            }

            return APSession.ConnectionInfo.Uuid;
        }
    }
    
    public static int Slot
    {
        get
        {
            if (!Connected)
            {
                return -1;
            }

            return APSession.ConnectionInfo.Slot;
        }
    }
    
    public static string Uri
    {
        get
        {
            if (!Connected)
            {
                return "";
            }

            return connData.Uri;
        }
    }
    
    public static string SlotName
    {
        get
        {
            if (!Connected)
            {
                return "";
            }

            return connData.SlotName;
        }
    }

    public static LoginResult ConnectToAPServer(APConnData cdata)
    {
        Logger.Log(LogLevel.Debug, "SJAP", $"Attempting to connect to APServer with connection data {cdata.Uri}, {cdata.SlotName}.");
        
        connData = cdata;
        APSession = ArchipelagoSessionFactory.CreateSession(cdata.Uri);
        LoginResult loginResult = APSession.TryConnectAndLogin(APConnData.Game, cdata.SlotName, ItemsHandlingFlags.AllItems, password: cdata.Password, requestSlotData: true);
        
        if (!loginResult.Successful)
        {
            return loginResult;
        }
        Logger.Log(LogLevel.Info, "SJAP", $"Connected to APServer with connection data {cdata.Uri}, {cdata.SlotName}.");
        
        APSession.Socket.ErrorReceived += APSession_ErrorReceived;
        APSession.Socket.SocketClosed += OnDisconnect;
        APSession.MessageLog.OnMessageReceived += OnMessageReceivedFromAP;
        SetupSession((LoginSuccessful)loginResult, APSession.RoomState.Seed);
        return loginResult;
    }

    private static void SetupSession(LoginSuccessful loginResult, string roomId)
    {
        var slotData = loginResult.SlotData;
        connData.SetupSessionData(slotData, roomId);

        ValidLocations = APSession.Locations.AllLocations;
        SJArchipelagoModule.SaveData.ConnectionData = connData.ToString();
        SJArchipelagoModule.SaveData.SJAPSaveFile = true;
        
        var options = ((JObject)slotData["options"]).ToObject<Dictionary<string, object>>();
        SJArchipelagoModule.SaveData.Gymsanity = (long) options["gym_sanity"];
        SJArchipelagoModule.SaveData.Catsanity = (long) options["cat_sanity"];
        SJArchipelagoModule.SaveData.Silversanity = (long) options["silver_sanity"];
        SJArchipelagoModule.SaveData.CollectOnHeartsideComplete = (long) options["collect_on_heartside_complete"];
        SJArchipelagoModule.SaveData.UnrandomizedInteractables = ((JArray)slotData["unrandomized_interactables"]).ToObject<HashSet<long>>();
        SJArchipelagoModule.SaveData.MapSwapMappings = ((JObject)slotData["SID_placement_dict"]).ToObject<Dictionary<string, string>>();
        SJArchipelagoModule.SaveData.GoalMaps = ((JArray)slotData["goal_maps"]).ToObject<HashSet<string>>();
        SJArchipelagoModule.SaveData.AllowedMapSIDs = ((JArray)slotData["allowed_maps"]).ToObject<HashSet<string>>();
        SJArchipelagoModule.SaveData.RequiredHearts = ((JObject)slotData["heartside_heart_requirements"]).ToObject<Dictionary<long, long>>();
        SJArchipelagoModule.SaveData.EnabledDifficulties = ((JArray)slotData["enabled_difficulties"]).ToObject<List<long>>();
        
        ResyncAll();
        
        APSession.Items.ItemReceived += OnItemReceivedFromAP;
    }
    
    public static bool Disconnect()
    {
        if (!Connected)
        {
            return false;
        }
        Task.Run(APSession.Socket.DisconnectAsync);
        return true;
    }

    private static void OnDisconnect(string reason)
    {
        Logger.Log(LogLevel.Info, "SJAP", $"Disconnected from APServer with reason {reason}.");
    }

    private static void OnItemReceivedFromAP(IReceivedItemsHelper receivedItemsHelper)
    {
        while (receivedItemsHelper.PeekItem() != null)
        {
            var itemId = receivedItemsHelper.PeekItem().ItemId;
            receivedItemsHelper.DequeueItem();
            ApplyItem(itemId);
        }
    }

    private static void OnMessageReceivedFromAP(LogMessage msg)
    {
        APChat.Chat(msg.ToString());
    }

    private static HashSet<string> SocketWarningsAlreadyShown = new();
    
    private static void APSession_ErrorReceived(Exception e, string msg)
    {
        if (SocketWarningsAlreadyShown.Contains(msg))
        {
            return;
        }
        SocketWarningsAlreadyShown.Add(msg);
        APChat.Chat($"APClient: The APServer encountered an error: {msg}");
        Logger.Log(
            LogLevel.Warn, 
            "SJAP", 
            $"Receive error from APSession: '{msg}'\n" +
            $"{e.StackTrace}");
    }


    public static void Say(string msg)
    {
        if (!Connected)
        {
            return;
        }
        APSession.Say(msg);
    }

    public static void ResyncAll()
    {
        if (!Connected)
        {
            return;
        }
        ResyncItems();
        ResyncLocations();
        MapEntranceMod.MapUnlockHandler();
    }
    

    public static void ResyncLocations()
    {
        // the server will always have less completed locations than the save data
        // probably
        // unless the user connects to a save file that has less progress than the server (different room seeds)
        // i plan to handle this in other ways, but right now, lets just ignore this glaring fucking problem
        var locations = APSession.Locations.AllLocationsChecked;
        HashSet<long> savedLocations = new HashSet<long>(SJArchipelagoModule.SaveData.CheckedLocations);
        foreach (var location in locations)
        {
            savedLocations.Remove(location);
        }

        foreach (var missedLocation in savedLocations)
        {
            CompleteLocation([missedLocation]);
        }
    }

    public static void ResyncItems()
    {
        var items = APSession.Items.AllItemsReceived;
        
        // since this is a full resync done on connection, we overwrite the items save data.
        SJArchipelagoModule.SaveData.BeginnerHearts = 0;
        SJArchipelagoModule.SaveData.IntermediateHearts = 0;
        SJArchipelagoModule.SaveData.AdvancedHearts = 0;
        SJArchipelagoModule.SaveData.ExpertHearts = 0;
        SJArchipelagoModule.SaveData.GrandmasterHearts = 0;
        SJArchipelagoModule.SaveData.ProgressiveDifficulties = 0;
        SJArchipelagoModule.SaveData.Strawberries = 0;
        SJArchipelagoModule.SaveData.UnlockedInteractables.Clear();
        SJArchipelagoModule.SaveData.UnlockedMapSIDs.Clear();
        foreach (var item in items)
        {
            var itemId = item.ItemId;
            ApplyItem(itemId);
        }
    }

    public static bool CheckLocationsComplete(long[] apWorldIDs)
    {
        // this specifically checks if ALL locations passed are complete. if one of them isnt, it returns false.
        var allComplete = true;
        foreach (var apWorldID in apWorldIDs)
        {
            if (!APSession.Locations.AllLocationsChecked.Contains(apWorldID))
            {
                allComplete = false;
                break;
            }
        }

        return allComplete;
    }
    
    public static void CompleteLocation(long[] apWorldID)
    {
        if (!Connected)
        {
            return;
        }
        APSession.Locations.CompleteLocationChecks(apWorldID);
    }

    public static bool IsValidLocation(long apWorldID)
    {
        if (ValidLocations != null)
        {
            return ValidLocations.Contains(apWorldID);
        }

        return false;
    }
    
    private static void ApplyItem(long itemID)
    {
        if (itemID >= ItemHandler.IDOffsetNonProgression)
        {
            return;
        }

        if (itemID >= ItemHandler.IDOffsetNonInteractables)
        {
            switch (itemID)
            {
                case 1000:
                    SJArchipelagoModule.SaveData.ProgressiveDifficulties++;
                    MapEntranceMod.MapUnlockHandler();
                    return;
                case 1001:
                    SJArchipelagoModule.SaveData.BeginnerHearts++;
                    MapEntranceMod.HeartsideUnlockHandler();
                    return;
                case 1002:
                    SJArchipelagoModule.SaveData.IntermediateHearts++;
                    MapEntranceMod.HeartsideUnlockHandler();
                    return;
                case 1003:
                    SJArchipelagoModule.SaveData.AdvancedHearts++;
                    MapEntranceMod.HeartsideUnlockHandler();
                    return;
                case 1004:
                    SJArchipelagoModule.SaveData.ExpertHearts++;
                    MapEntranceMod.HeartsideUnlockHandler();
                    return;
                case 1005:
                    SJArchipelagoModule.SaveData.GrandmasterHearts++;
                    MapEntranceMod.HeartsideUnlockHandler();
                    return;
                default:
                    return;
            }
        }

        if (itemID > 0)
        {
            SJArchipelagoModule.SaveData.UnlockedInteractables.Add(itemID);
            return;
        }
    }

    public static void CompleteGoal()
    {
        if (!Connected)
        {
            return;
        }
        APSession.SetGoalAchieved();
    }
}