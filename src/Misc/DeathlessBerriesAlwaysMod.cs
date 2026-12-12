using System;
using System.Collections.Generic;
using System.Reflection;
using Celeste.Mod.CollabUtils2.Entities;
using Celeste.Mod.Helpers;
using Celeste.Mod.SJArchipelago.Locations;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;

namespace Celeste.Mod.SJArchipelago.Misc;

public class DeathlessBerriesAlwaysMod
{
    private static Hook silverHook;
    private static ILHook goldenHook;
    
    public static void Load()
    {
        goldenHook = new ILHook(typeof(Level).GetMethod("orig_LoadLevel", BindingFlags.Public | BindingFlags.Instance), ModGolden.OnOrigLoadLevel);
        silverHook = new Hook(typeof(SilverBerry).GetConstructor(BindingFlags.Public | BindingFlags.Instance,
            [typeof(EntityData), typeof(Vector2), typeof(EntityID)]), ModSilver.OnSilverCtor);
    }

    public static void Unload()
    {
        goldenHook.Dispose();
        silverHook.Dispose();
    }

    private static class ModSilver
    {
        internal static void OnSilverCtor(Action<SilverBerry, EntityData, Vector2, EntityID> orig, SilverBerry self,  EntityData data, Vector2 offset, EntityID gid)
        {
            // potentially make this only spawn silvers you have enabled.
            if (SJArchipelagoModule.SaveData.SJAPSaveFile)
            {
                var areaSid = SaveData.Instance.CurrentSession_Safe.Area.SID;
                var entityId = gid.Key;
                var fullId = areaSid + "=^.^=" + entityId;
                if (LocationHandler.IsLocationInAPWorld(fullId) == -1)
                {
                    orig(self, data, offset, gid);
                    return;
                }
                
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
    
    private static class ModGolden
    {
        private static bool IsLocationInAPWorld(EntityID entityID)
        {
            var areaSid = SaveData.Instance.CurrentSession_Safe.Area.SID;
            var entityId = entityID.Key;
            var fullId = areaSid + "=^.^=" + entityId;
            return LocationHandler.IsLocationInAPWorld(fullId) != -1;
        }
        
        internal static void OnOrigLoadLevel(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);
            cursor.GotoNextBestFit(MoveType.Before,
                instr => instr.OpCode == OpCodes.And,
                instr => instr.OpCode == OpCodes.Brfalse,
                instr => instr.OpCode == OpCodes.Ldarg_0,
                instr => instr.OpCode == OpCodes.Ldloc_S,
                instr => instr.OpCode == OpCodes.Ldloc_S,
                instr => instr.OpCode == OpCodes.Ldloc_S,
                instr => instr.MatchNewobj<Strawberry>());
            
            cursor.Index += 1;
            cursor.Emit(OpCodes.Pop);
            cursor.Emit(OpCodes.Ldloc, 19);
            cursor.EmitDelegate(IsLocationInAPWorld);
        }
    }
    
    
}