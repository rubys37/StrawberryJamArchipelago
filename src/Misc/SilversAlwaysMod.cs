using System;
using System.Collections.Generic;
using System.Reflection;
using Celeste.Mod.CollabUtils2.Entities;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;

namespace Celeste.Mod.SJArchipelago.Misc;

public class SilversAlwaysMod
{
    private static Hook silverHook;
    
    public static void Load()
    {
        silverHook = new Hook(typeof(SilverBerry).GetConstructor(BindingFlags.Public | BindingFlags.Instance,
            [typeof(EntityData), typeof(Vector2), typeof(EntityID)]), ModSilver.OnSilverCtor);
    }

    public static void Unload()
    {
        silverHook.Dispose();
    }

    private static class ModSilver
    {
        internal static void OnSilverCtor(Action<SilverBerry, EntityData, Vector2, EntityID> orig, SilverBerry self,  EntityData data, Vector2 offset, EntityID gid)
        {
            // potentially make this only spawn silvers you have enabled.
            if (SJArchipelagoModule.SaveData.SJAPSaveFile)
            {
                // wild problem to have but it is a problem.
                if (data.Values == null)
                {
                    data.Values = new Dictionary<string, object>();
                }
                data.Values["alwaysSpawn"] = true;
            }
            orig(self, data, offset, gid);
        }
    }
    
}