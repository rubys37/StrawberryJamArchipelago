using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace Celeste.Mod.SJArchipelago.Misc;

public class StrawberryCounterAlwaysMod
{
    
    public static void Load()
    {
        IL.Celeste.GameplayStats.Render += ModGameplayStats.OnRender;
    }

    public static void Unload()
    {
        IL.Celeste.GameplayStats.Render -= ModGameplayStats.OnRender;
    }

    private static class ModGameplayStats
    {
        internal static void OnRender(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);
            // finds this line:
            // if (!areaModeStats.Completed && !SaveData.Instance.CheatMode && !SaveData.Instance.DebugMode)
            if (cursor.TryGotoNext(MoveType.Before, instr => instr.OpCode == OpCodes.Brfalse))
            {
                // skips to the next section of code without doing these checks.
                cursor.Emit(OpCodes.Pop);
                cursor.Emit(OpCodes.Br, cursor.Next.Next);
            }
        }
    }

}