using System;
using Celeste.Mod.SJArchipelago.Archipelago;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Locations;
using Celeste.Mod.SJArchipelago.MapMods;
using Celeste.Mod.SJArchipelago.Misc;

namespace Celeste.Mod.SJArchipelago;

public class SJArchipelagoModule : EverestModule
{
    public static SJArchipelagoModule Instance { get; private set; }

    public override Type SettingsType => typeof(SJArchipelagoModuleSettings);
    public static SJArchipelagoModuleSettings Settings => (SJArchipelagoModuleSettings) Instance._Settings;

    public override Type SessionType => typeof(SJArchipelagoModuleSession);
    public static SJArchipelagoModuleSession Session => (SJArchipelagoModuleSession) Instance._Session;

    public override Type SaveDataType => typeof(SJArchipelagoModuleSaveData);
    public static SJArchipelagoModuleSaveData SaveData => (SJArchipelagoModuleSaveData) Instance._SaveData;


    public SJArchipelagoModule()
    {
        Instance = this;
#if DEBUG
        // debug builds use verbose logging
        Logger.SetLogLevel("SJAP", LogLevel.Verbose);
#else
        // release builds use info logging to reduce spam in log files
        Logger.SetLogLevel("SJAP", LogLevel.Info);
#endif
    }

    public override void Load()
    {
        foreach (LoadableItemMod item in EntityBehavior.LoadedItemBehaviorMods) item.Load();
        LocationBehavior.Load();
        LocationHandler.Load(); // no unload since it just loads in json data.
        APChat.Load();
        MapEntranceMod.Load();
        DeathlessBerriesAlwaysMod.Load();
        StrawberryCounterAlwaysMod.Load();
    }

    public override void Unload()
    {
        foreach (LoadableItemMod item in EntityBehavior.LoadedItemBehaviorMods)
        {
            item.Unload();
        }
        MapEntranceMod.Unload();
        LocationBehavior.Unload();
        APChat.Unload();
        DeathlessBerriesAlwaysMod.Unload();
        StrawberryCounterAlwaysMod.Unload();
    }
}
