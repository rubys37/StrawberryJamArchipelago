using System;
using Celeste.Mod.SJArchipelago.Archipelago;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Locations;
using Celeste.Mod.SJArchipelago.Maps;
using Celeste.Mod.SJArchipelago.Misc;
using Monocle;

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
        MapHandler.Load();
        EntityBehavior.Load();
        LocationBehavior.Load();
        LocationHandler.Load(); // needs to load after maps
        APChat.Load();
        DeathlessBerriesAlwaysMod.Load();
        StrawberryCounterAlwaysMod.Load();
        APJournal.Load();
        // DeathlessLeniency.Load();
        // TODO: ^^
    }

    public override void Unload()
    {
        MapHandler.Unload();
        EntityBehavior.Unload();
        LocationBehavior.Unload();
        LocationHandler.Unload();
        APChat.Unload();
        DeathlessBerriesAlwaysMod.Unload();
        StrawberryCounterAlwaysMod.Unload();
        APJournal.Unload();
        //DeathlessLeniency.Unload();
    }
}
