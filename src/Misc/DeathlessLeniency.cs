using System;
using System.Numerics;
using System.Reflection;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Vector2 = Microsoft.Xna.Framework.Vector2;
using Vector3 = Microsoft.Xna.Framework.Vector3;


namespace Celeste.Mod.SJArchipelago.Misc;

public class DeathlessLeniency
{
    private static ILHook dieHook;

    public static void Load()
    {
        dieHook = new ILHook(typeof(Player).GetMethod("orig_Die", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), ModDie.ModOrigDie);
    }

    public static void Unload()
    {
        dieHook.Dispose();
    }

    private static class ModDie
    {
        // TODO: does not work yet, ill do more when i actually try to implement this feature into ap, but not until later.
        internal static void ModOrigDie(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);
            
            // looking for: if (goldenStrawb != null)
            if (cursor.TryGotoNext(MoveType.After, 
                    instr => instr.OpCode == OpCodes.Stloc_3,
                    instr => instr.OpCode == OpCodes.Ldloc_2
                    ))
            {
                return;
            }

            cursor.Index += 1;
            cursor.Emit(OpCodes.Pop);
            cursor.Emit(OpCodes.Ldc_I4_0);
        }
    }
}