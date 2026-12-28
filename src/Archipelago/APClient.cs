using System;
using System.Collections.Concurrent;
using System.Threading;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Maps;
using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using Mono.Collections.Generic;
using Monocle;
using Newtonsoft.Json.Linq;
using YamlDotNet.Core.Tokens;


namespace Celeste.Mod.SJArchipelago.Archipelago;

public class APConnData
{
    public const string GAME = "Celeste: Strawberry Jam";
    public const string OLD_GAME = "Strawberry Jam";
    public static readonly Version VERSION = new Version(0, 6, 7);
    public string Uri;
    public string SlotName;
    public string Password;

    public string RoomId;
    public int CurrentItemIndex;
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

    public void SetupSessionData(Dictionary<string, object> roomSlotData, string roomId, int currentItemIndex)
    {
        SlotData = roomSlotData;
        RoomId = roomId;
        CurrentItemIndex = currentItemIndex;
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
    
    private static APChat.WarnEntity WarnEntity;
    private static int CurrentSaveSlot;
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

    public static LoginResult ConnectToAPServer(APConnData cdata, bool legacy)
    {
        if (SJArchipelagoModule.SaveData == null)
        {
            Logger.Log(LogLevel.Warn, "SJAP", $"Attempt to connect failed because the save data was null.");
            APChat.ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_NoSaveData"));
            return new LoginFailure("Could not initiate connection due to null save data.");
        }
        
        Logger.Log(LogLevel.Info, "SJAP", $"Attempting to connect to APServer with connection data {cdata.Uri}, {cdata.SlotName}, Legacy {legacy}.");
        CurrentSaveSlot = SaveData.LoadedModSaveDataIndex;
        connData = cdata;
        APSession = ArchipelagoSessionFactory.CreateSession(cdata.Uri);
        var game = legacy ? APConnData.OLD_GAME : APConnData.GAME;
        LoginResult loginResult = APSession.TryConnectAndLogin(
            game, 
            cdata.SlotName, 
            ItemsHandlingFlags.AllItems, 
            version: APConnData.VERSION,
            password: cdata.Password, 
            requestSlotData: true
            );
        
        if (!loginResult.Successful)
        {
            Disconnect();
            return loginResult;
        }
        Logger.Log(LogLevel.Info, "SJAP", $"Created connection to APServer with connection data {cdata.Uri}, {cdata.SlotName}.");

        // this is either null if the saved connection data is null, or it is the old room seed of the old connected slot.
        var savedRoomID = connData.RoomId;
        var remoteRoomID = APSession.RoomState.Seed;
        if (savedRoomID != null &&
            remoteRoomID != null &&
            (savedRoomID != remoteRoomID))
            
        {
            // the saved seed does not match the current room seed. warn the user.
            Logger.Warn("SJAP", $"CONFLICT detected in saved room ID {savedRoomID} and remote room ID {remoteRoomID}. Warning the user.");

            var coroutineEntity = new APChat.WarnEntity { new Coroutine(APChat.WarnRoomIDConflict(loginResult, remoteRoomID, RemoveCoroutine)) };
            WarnEntity = coroutineEntity;
            Engine.Scene.Add(WarnEntity);
            
            return loginResult;
            // note that the above coroutine runs SetupSession if the user wants to connect.
        }
        
        SetupSession((LoginSuccessful)loginResult, APSession.RoomState.Seed);
        return loginResult;
    }

    private static void RemoveCoroutine()
    {
        WarnEntity?.RemoveSelf();
    }

    public static void SetupSession(LoginSuccessful loginResult, string roomId)
    {
        APSession.Socket.ErrorReceived += APSession_ErrorReceived;
        APSession.Socket.SocketClosed += OnDisconnect;
        APSession.MessageLog.OnMessageReceived += OnMessageReceivedFromAP;
        
        var slotData = loginResult.SlotData;
        
        connData.SetupSessionData(slotData, roomId, APSession.Items.Index);

        SJArchipelagoModule.SaveData.ValidLocations = APSession.Locations.AllLocations.ToHashSet();
        SJArchipelagoModule.SaveData.ConnectionData = connData.ToString();
        SJArchipelagoModule.SaveData.SJAPSaveFile = true;
        
        var options = ((JObject)slotData["options"]).ToObject<Dictionary<string, object>>();
        SJArchipelagoModule.SaveData.Gymsanity = (long) options["gym_sanity"];
        SJArchipelagoModule.SaveData.Catsanity = (long) options["cat_sanity"];
        SJArchipelagoModule.SaveData.Silversanity = (long) options["silver_sanity"];
        SJArchipelagoModule.SaveData.Goldensanity = (long) options["golden_sanity"];
        SJArchipelagoModule.SaveData.CollectOnHeartsideComplete = (long) options["collect_on_heartside_complete"];
        SJArchipelagoModule.SaveData.UnrandomizedInteractables = ((JArray)slotData["unrandomized_interactables"]).ToObject<HashSet<long>>();
        SJArchipelagoModule.SaveData.MapSwapMappings = ((JObject)slotData["SID_placement_dict"]).ToObject<Dictionary<string, string>>();
        SJArchipelagoModule.SaveData.GoalMaps = ((JArray)slotData["goal_maps"]).ToObject<HashSet<string>>();
        SJArchipelagoModule.SaveData.AllowedMapSIDs = ((JArray)slotData["allowed_maps"]).ToObject<HashSet<string>>();
        SJArchipelagoModule.SaveData.RequiredHearts = ((JObject)slotData["heartside_heart_requirements"]).ToObject<Dictionary<long, long>>();
        SJArchipelagoModule.SaveData.EnabledDifficulties = ((JArray)slotData["enabled_difficulties"]).ToObject<List<long>>();
        
        // avoid running into backwards compatibility issues.
        if (options.TryGetValue("map_progression", out var value))
        {
            SJArchipelagoModule.SaveData.MapProgressionType = (long)value;
        }
        
        ResyncAll();
        On.Monocle.Engine.Update += OnEngineUpdate;
        APSession.Items.ItemReceived += OnItemReceivedFromAP;
    }
    
    private static ConcurrentBag<long> receivedItemIds = new();
    private static void OnEngineUpdate(On.Monocle.Engine.orig_Update orig, Engine self, GameTime gameTime)
    {
        orig(self, gameTime);
        if (!Connected)
        {
            return;
        }

        if (SaveData.LoadedModSaveDataIndex != CurrentSaveSlot)
        {
            Logger.Error("SJAP", "The user attempted to switch save files while connected. Forcing a disconnect.");
            APChat.ChatAnnotated(Dialog.Get("SJArchipelago_Chat_APServer_CannotMoveSaveFilesWhileConnected"));
            Disconnect();
            RemoveCoroutine();
        }
        
        while (receivedItemIds.TryTake(out var itemID))
        {
            if (connData.CurrentItemIndex >= APSession.Items.Index)
            {
                return;
            }
            connData.CurrentItemIndex += 1;
            ApplyItem(itemID);
        }
    }
    
    public static bool Disconnect()
    {
        if (!Connected)
        {
            return false;
        }
        Task.Run(APSession.Socket.DisconnectAsync);
        On.Monocle.Engine.Update -= OnEngineUpdate;
        return true;
    }

    private static void OnDisconnect(string reason)
    {
        Logger.Log(LogLevel.Info, "SJAP", $"Disconnected from APServer with reason {reason}.");
        On.Monocle.Engine.Update -= OnEngineUpdate;
    }

    private static void OnItemReceivedFromAP(IReceivedItemsHelper receivedItemsHelper)
    {
        while (receivedItemsHelper.PeekItem() != null)
        {
            var itemId = receivedItemsHelper.PeekItem().ItemId;
            receivedItemsHelper.DequeueItem();
            receivedItemIds.Add(itemId);
        }
    }

    private static void OnMessageReceivedFromAP(LogMessage msg)
    {
        APChat.ChatFromAPMessage(msg);
    }

    private static HashSet<string> SocketWarningsAlreadyShown = new();
    private static void APSession_ErrorReceived(Exception e, string msg)
    {
        if (SocketWarningsAlreadyShown.Contains(msg))
        {
            return;
        }
        SocketWarningsAlreadyShown.Add(msg);
        var displayMsg = string.Format(Dialog.Get("SJArchipelago_Chat_APServer_APServerError"), msg);
        APChat.ChatAnnotated(displayMsg);
        Logger.Log(
            LogLevel.Warn, 
            "SJAP", 
            $"Receive error from APSession: '{msg}'\n" +
            $"{e.StackTrace}");
        
        On.Monocle.Engine.Update -= OnEngineUpdate;
    }
    
    public static void Say(string msg)
    {
        if (!Connected)
        {
            return;
        }
        APSession.Say(msg);
    }

    public static bool ResyncAll()
    {
        if (!Connected)
        {
            return false;
        }
        ResyncItems();
        ResyncLocations();
        MapHandler.MapUnlockHandler();
        MapHandler.HeartsideUnlockHandler();
        return true;
    }

    private static void ResyncLocations()
    {
        var serverCheckedLocations = APSession.Locations.AllLocationsChecked;
        var localCheckedLocations = SJArchipelagoModule.SaveData.CheckedLocations.ToHashSet();

        if (localCheckedLocations.IsProperSubsetOf(serverCheckedLocations))
        {
            // probably means that the slot was played elsewhere. resync savedata up to network locations.
            SJArchipelagoModule.SaveData.CheckedLocations = serverCheckedLocations.ToHashSet();
            return;
        }
        
        foreach (var location in serverCheckedLocations)
        {
            localCheckedLocations.Remove(location);
        }
        // local checked locations now does not contain any locations already on the server.
        CompleteLocation(localCheckedLocations.ToArray());
    }

    private static void ResyncItems()
    {
        // since this is a full resync done on connection, we overwrite the items save data.
        SJArchipelagoModule.SaveData.BeginnerHearts = 0;
        SJArchipelagoModule.SaveData.IntermediateHearts = 0;
        SJArchipelagoModule.SaveData.AdvancedHearts = 0;
        SJArchipelagoModule.SaveData.ExpertHearts = 0;
        SJArchipelagoModule.SaveData.GrandmasterHearts = 0;
        SJArchipelagoModule.SaveData.ProgressiveDifficulties = 0;
        SJArchipelagoModule.SaveData.ProgressiveLobbies = 0;
        SJArchipelagoModule.SaveData.Strawberries = 0;
        SJArchipelagoModule.SaveData.UnlockedInteractables.Clear();
        SJArchipelagoModule.SaveData.UnlockedMapSIDs.Clear();
        
        // we can apply every item, then empty the item queue.
        var items = APSession.Items.AllItemsReceived;
        foreach (var item in items)
        {
            ApplyItem(item.ItemId);
        }

        while (APSession.Items.PeekItem() != null)
        {
            APSession.Items.DequeueItem();
        }

        connData.CurrentItemIndex = APSession.Items.Index;
    }

    public static bool CheckLocationsComplete(long[] apWorldIDs)
    {
        // this specifically checks if ALL locations passed are complete. if one of them isnt, it returns false.
        if (!Connected)
        {
            return false;
        }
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
                    MapHandler.MapUnlockHandler();
                    return;
                case 1001:
                    SJArchipelagoModule.SaveData.BeginnerHearts++;
                    MapHandler.HeartsideUnlockHandler();
                    return;
                case 1002:
                    SJArchipelagoModule.SaveData.IntermediateHearts++;
                    MapHandler.HeartsideUnlockHandler();
                    return;
                case 1003:
                    SJArchipelagoModule.SaveData.AdvancedHearts++;
                    MapHandler.HeartsideUnlockHandler();
                    return;
                case 1004:
                    SJArchipelagoModule.SaveData.ExpertHearts++;
                    MapHandler.HeartsideUnlockHandler();
                    return;
                case 1005:
                    SJArchipelagoModule.SaveData.GrandmasterHearts++;
                    MapHandler.HeartsideUnlockHandler();
                    return;
                case 1006:
                    SJArchipelagoModule.SaveData.ProgressiveLobbies++;
                    MapHandler.MapUnlockHandler();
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

    public static async Task<List<long>> GetFindingHintedPriorityLocations()
    {
        if (!Connected)
        {
            return new List<long>();
        }
        var hints = await APSession.Hints.GetHintsAsync();
        var locationIDs = new List<long>();
        foreach (var hint in hints)
        {
            if (hint.FindingPlayer != Slot || hint.Status != HintStatus.Priority)
            {
                continue;
            }
            locationIDs.Add(hint.LocationId);
        }

        return locationIDs;
    }
}