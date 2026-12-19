using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Celeste.Mod.SJArchipelago.Items;


public static class ItemHandler
{
    public const int IDOffsetVanillaItems = 1;
    public const int IDOffsetModdedItems = 100;
    public const int IDOffsetNonInteractables = 1000;
    public const int IDOffsetNonProgression = 2000;
    public enum Item {
        // 0-999 is for interactables
        // vanilla (1-31)
        IntroCrushers,
        Springs,
        TrafficBlocks,
        DashCrystals,
        DoubleDashCrystals,
        CassetteBlocks,
        DreamBlocks,
        StrawberrySeeds,
        Coins,
        SinkingPlatforms,
        MovingPlatforms,
        BlueClouds,
        PinkClouds,
        GreenBubbles,
        RedBubbles,
        MoveBlocks,
        SwapBlocks,
        DashSwitches,
        Seekers,
        TheoCrystals,
        Feathers,
        Kevins,
        Bumpers,
        BadelineOrbs,
        CoreConveyers,
        CoreBlocks,
        IceBalls,
        CoreSwitches,
        Pufferfish,
        Jellyfish,
        PowerBoxes,
        Birds,
        
        // modded entities (100-200)
        // introduced in beginner
        DreamDashCrystals,
        CerealBlocks,
        DashToggleBlocks,
        BlueSprings,
        BlueBubbles,
        SingleJumpCrystals,
        TripleJumpCrystals,
        GravityTriggers,
        BlueTimeCrystals,
        DashCrystalShards,
        TinyStrawberries,
        Roses,
        Pipes,
        TeleportFields,
        // introduced in intermediate
        Ziplines,
        PurpleBubbles,
        CrystalBombs,
        DashSprings,
        // introduced in advanced
        GrayTimeCrystals,
        GrayBubbles,
        PlatformJellyfish,
        Skateboard,
        MomentumSprings,
        Umbrella,
        PowerSwitchCrates,
        WormholeBubbles,
        FakeHearts,
        Portals,
        PinkBubbles,
        GravitySprings,
        // introduced in expert
        Batteries,
        CoreBubbles,
        BowlPuffers,
        GrabToggleGates,
        GlitchWalls,
        PropellerBoxes,
        JellyCrystals,
        CloudCrystals,
        RewindCrystals,
        SkyLanterns,
        BlueStopwatches,
        GrayStopwatches,
        GreenStopwatches,
        FloatingBubbles,
        DashBoostFields,
        AutoJumpCrystals,
        FlowerSprings,
        FlowerHyperBoosts,
        // introduced in gm
        BackgroundToggleSwitches,
        
        // progressive items that (may) unlock things start at id 1000
        ProgressiveDifficulty,
        BeginnerHeart,
        IntermediateHeart,
        AdvancedHeart,
        ExpertHeart,
        GrandmasterHeart,
        Strawberry,
        
        // filler items start at 2000
        Meow,
        Mrrrp,
    };

    public static long GetAPWorldIDFromEnum(Item item)
    {
        var apWorldID = (long)item;
        
        // DreamDashCrystals are the first modded entity in the list, and modded entities start with ID 100.
        if (item < Item.DreamDashCrystals)
        {
            apWorldID += IDOffsetVanillaItems;
        }
        else if (item is < Item.ProgressiveDifficulty and >= Item.DreamDashCrystals)
        {
            apWorldID += (IDOffsetModdedItems - (long)Item.DreamDashCrystals);
        }
        else if (item is < Item.Meow and >= Item.ProgressiveDifficulty)
        {
            apWorldID += IDOffsetNonInteractables - (long)Item.ProgressiveDifficulty;
        }
        else if (item >= Item.Meow)
        {
            apWorldID += IDOffsetNonInteractables - (long)Item.Meow;
        }
        return apWorldID;
    }
    
    public static long GetAPWorldIDFromString(string itemName)
    {
        // remove whitespace from itemName
        itemName = Regex.Replace(itemName, "\\s+", "");
        if (!Enum.TryParse(itemName, out Item item))
        {
            return -1;
        }

        return GetAPWorldIDFromEnum(item);
    }

    public static bool HasInteractable(Item item)
    {
        // this method should be called specifically for interactables (id<1000). we can return false otherwise.
        var apWorldID = GetAPWorldIDFromEnum(item);
        
        if (apWorldID >= IDOffsetNonInteractables)
        {
            return false;
        }
        
        if (SJArchipelagoModule.SaveData.UnrandomizedInteractables.Contains(apWorldID))
        {
            return true;
        }
        
        return SJArchipelagoModule.SaveData.UnlockedInteractables.Contains(apWorldID);
    }

    public static bool IsInLogic(List<string> logic)
    {
        // takes a list of item names and checks if those items are all in the save data.
        var inLogic = true;
        foreach (var item in logic)
        {
            var apWorldID = GetAPWorldIDFromString(item);
            if (!SJArchipelagoModule.SaveData.UnlockedInteractables.Contains(apWorldID) && !SJArchipelagoModule.SaveData.UnrandomizedInteractables.Contains(apWorldID))
            {
                inLogic = false;
                break;
            }
        }

        return inLogic;
    }
}

