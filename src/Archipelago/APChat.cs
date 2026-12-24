using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Archipelago.MultiClient.Net;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Maps;
using Celeste.Mod.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Monocle;
using MDraw = Monocle.Draw;
using MonoMod.Cil;

namespace Celeste.Mod.SJArchipelago.Archipelago;

// TO BE CLEAR: I DID NOT WRITE THE BASE OF THIS CODE
// I adopted this from rhelmot's bingoclient. There are some (a lot of) modifications to make it a bit (much) more thorough.
// https://github.com/rhelmot/CelesteBingoClient/blob/main/BingoClient/BingoChat.cs

public class APChat {
    private static List<string> ChatMessages = new List<string>();
    private static List<string> ChatHistory = new List<string>();
    private static List<float> ChatTimers = new List<float>();

    private static int[] LINE_HEIGHTS = [20, 27, 32, 40];
    private static int[] MARGINS = [2, 2, 3, 3];
    
    public static bool ChatOpen;
    private static string Buffer = "";
    private static bool Underscore;
    private static float UnderscoreCounter;
    private static bool InhibitOne;
    private static int ConsumeEscape = 0;

    private static bool AwaitingInput = false;

    public static void Load()
    {
        IL.Monocle.Engine.Update += HookUpdateEarly;
        On.Monocle.Engine.RenderCore += Render;
    }

    public static void Unload()
    {
        IL.Monocle.Engine.Update -= HookUpdateEarly;
        On.Monocle.Engine.RenderCore -= Render;

    }
    
    private static void HookUpdateEarly(ILContext il) 
    {
        var cursor = new ILCursor(il);
        if (!cursor.TryGotoNext(MoveType.After, insn => insn.MatchCall(typeof(MInput), "Update"))) {
            throw new Exception("Could not find patch point");
        }

        cursor.EmitDelegate(Update);
    }

    private static bool gameSawNothing;
    private static void Update() {
        if (gameSawNothing) {
            UneatInput();
        }

        if (ChatOpen) {
            EatInput();
        }
        gameSawNothing = ChatOpen;
        
        lock (ChatMessages) {
            for (int i = 0; i < ChatTimers.Count; i++) {
                ChatTimers[i] += Engine.RawDeltaTime;
                if (ChatTimers[i] > SJArchipelagoModule.Settings.ChatUI.FadeTime) {
                    ChatTimers.RemoveAt(i);
                    ChatMessages.RemoveAt(i);
                    i--;
                }
            }
        }

        if (ChatOpen) {
            if (MInput.Keyboard.Released(Keys.Escape)) {
                InhibitOne = true;
                Engine.Scene.OnEndOfFrame += () => {
                    TextInput.OnInput -= OnInput;
                    ChatOpen = false;
                    InhibitOne = false;
                };
                ConsumeEscape = 2;
            }
        } else {
            if (SJArchipelagoModule.Settings.OpenChat.Pressed &&
                !Engine.Commands.Open &&
                !IsInappropriateTimeForMenu()) {
                TextInput.OnInput += OnInput;
                ChatOpen = true;
                InhibitOne = true;
                Engine.Scene.OnEndOfFrame += () => InhibitOne = false;
            }
        }

        UnderscoreCounter += Engine.RawDeltaTime;
        while (UnderscoreCounter >= 0.5f) {
          UnderscoreCounter -= 0.5f;
          Underscore = !Underscore;
        }

        if (ConsumeEscape > 0)
        {
            Input.ESC.ConsumePress();
            ConsumeEscape--;
        }
    }
    
    private static KeyboardState personalKeyboard;
    private static GamePadState[] personalGamepads = {default, default, default, default};
    private static MouseState personalMouse;
    private static void EatInput() 
    {
        // prevent game from seeing any inputs
        // but keep a copy so we can get accurate pressed/released data for ourselves
        personalKeyboard = MInput.Keyboard.CurrentState;
        personalMouse = MInput.Mouse.CurrentState;
        for (var i = 0; i < 4; i++) {
            personalGamepads[i] = MInput.GamePads[i].CurrentState;
        }
        MInput.UpdateNull();
    }

    private static void UneatInput()
    {
        MInput.Keyboard.PreviousState = personalKeyboard;
        MInput.Mouse.PreviousState = personalMouse;
        for (var i = 0; i < 4; i++) {
            MInput.GamePads[i].PreviousState = personalGamepads[i];
        }
    }

    private static void OnInput(char ch) {
        if (InhibitOne) {
            InhibitOne = false;
            return;
        }

        if (!ChatOpen) {
            return;
        }

        Underscore = false;
        UnderscoreCounter = 0f;
        switch (ch)
        {
            case '\r':
            case '\n':
            {
                if (Buffer == "") return;
                if (AwaitingInput)
                {
                    AwaitingInput = false;
                }
                else
                {
                    HandleChat(Buffer);
                    Buffer = "";
                }

                break;
            }
            case '\b':
            {
                if (Buffer.Length > 0) 
                {
                    Buffer = Buffer.Substring(0, Buffer.Length - 1);
                }

                break;
            }
            default:
            {
                if (!char.IsControl(ch)) 
                {
                    Buffer += ch;
                }

                break;
            }
        }
    }
    
    private static bool IsInappropriateTimeForMenu() {
        return (Engine.Scene is Overworld ow && (ow.Current is OuiModOptions || ow.Current is OuiFileNaming)) ||
               Engine.Scene.Entities.FindFirst<ButtonConfigUI>() != null ||
               Engine.Scene.Entities.FindFirst<KeyboardConfigUI>() != null ||
               ChatOpen;
    }

    private static List<string> SplitTextToLines(string text, bool trimEnd)
    {
        text = trimEnd ? text.Trim() : text.TrimStart();
        
        var maxLineWidth = (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth - 40f;
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var splitText = new List<string>();
        
        do
        {
            var indexToSplit = SplitSingleLineOffText(text, maxLineWidth, scale);
            splitText.Add(text.Substring(0, indexToSplit));
            text = text.Substring(indexToSplit, text.Length - indexToSplit);
            text = trimEnd ? text.Trim() : text.TrimStart();
        } while (text.Length != 0);

        return splitText;
    }

    private static int SplitSingleLineOffText(string text, float maxLineWidth, float scale)
    {
        if (ActiveFont.Measure(text).X * scale <= maxLineWidth)
        {
            return text.Length;
        }
        var testSplitText = text.Split(" ").ToList();
        var testLine = "";
        foreach (var word in testSplitText)
        {
            var previousLength = testLine.Length;
            if (previousLength == 0)
            {
                testLine = word;
            }
            else
            {
                testLine += (" " + word);
            }
            var testLineWidth = ActiveFont.Measure(testLine).X * scale;
            if (testLineWidth <= maxLineWidth)
            {
                continue;
            }

            if (previousLength != 0)
            {
                return previousLength;
            }
            // we've got a problem, this entire word is too large for linewidth to handle and there are no spaces to split at.
            // we will just search for the first index where the line isnt too wide and split there instead.
            var index = 1;
            do
            {
                testLine = text.Substring(0, index);
                testLineWidth = ActiveFont.Measure(testLine).X * scale;
                index += 1;
            } while (testLineWidth <= maxLineWidth);

            return index - 1;
        }
        return -1;
    }

    private static float GetBaseX(float maxWidth)
    {
        // the baseX is hard. depending on justify and chat position, it needs to be in different positions.
        // chat renders from the left position to the right if justify is left (0, rise). else, it renders from the right.
        // there are 4 positions we need to render the x for chat from
        // case 1: left position, left align. render at 20
        // case 2: left position, right align (why), render at 20 + maxWidth
        // case 3: right position, left align, render at 1900 - maxWidth
        // case 4: right position, right align, render at 1900
        var chatPosition = (int)SJArchipelagoModule.Settings.ChatUI.ChatPosition;
        var textAlign = (int)SJArchipelagoModule.Settings.ChatUI.TextAlign;
        switch (chatPosition, textAlign)
        {
            // left pos, left align
            case (0, 0):
                return 20f;
            
            // left pos, right align
            case (0, 1):
                return 20f + maxWidth;
            
            // right pos, left align
            case (1, 0):
                return 1900 - maxWidth;
            
            // right pos, right align
            case (1, 1):
                return 1900f;
                
            default:
                return 20f;
        }
    } 
    

    private static void Render(On.Monocle.Engine.orig_RenderCore orig, Engine self) {
        // lots of reused code here, this can be a lot better.
        
        orig(self);
        if (Dialog.Language == null || ActiveFont.Font == null || ActiveFont.Font.Sizes.Count == 0) {
            return;
        }
        
        MDraw.SpriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.LinearClamp,
            DepthStencilState.None,
            RasterizerState.CullNone,
            null,
            Engine.ScreenMatrix);

        var lineHeight = LINE_HEIGHTS[(int)SJArchipelagoModule.Settings.ChatUI.FontSize];
        var margin = MARGINS[(int)SJArchipelagoModule.Settings.ChatUI.FontSize];
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var maxWidth = (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth;
        var nLines = 0;
        
        var currentBaseY = 1080f - 10f;
        
        // prompt rendering
        if (ChatOpen) {
            var uch = Underscore ? "_" : "";
            var prompt = "> " + Buffer;
            var indentWidth = ActiveFont.Measure("> ").X * scale;
            var promptLines = SplitTextToLines(prompt, false);
            var promptWidth = 0f;
            float promptX;
            if ((int)SJArchipelagoModule.Settings.ChatUI.ChatPosition == 0)
            {
                promptX = 10f;
            }
            else
            {
                promptX = 1930 - maxWidth;
            }

            foreach (var line in promptLines)
            {
                var lineMeasure = ActiveFont.Measure(line) * scale;
                promptWidth = Math.Max(lineMeasure.X, promptWidth);
            }
            
            for (var lineIndex = promptLines.Count - 1; lineIndex >= 0; lineIndex--)
            {
                var line = promptLines[lineIndex];
                
                // i lost the plot i actually have no idea what is happening.
                if (promptLines.Count != 1 && lineIndex != 0)
                {
                    ActiveFont.DrawOutline(line, new Vector2(promptX + indentWidth, currentBaseY), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                }
                else if (lineIndex == promptLines.Count - 1)
                {
                    ActiveFont.DrawOutline(line, new Vector2(promptX, currentBaseY), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                }
                else
                {
                    ActiveFont.DrawOutline(line, new Vector2(promptX, currentBaseY), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                }

                if (lineIndex == promptLines.Count - 1)
                {
                    var underscoreX = promptLines.Count != 1 ? promptX + promptWidth + indentWidth : promptX + promptWidth;
                    ActiveFont.DrawOutline(uch, new Vector2(underscoreX, currentBaseY), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                }

                currentBaseY -= lineHeight;
            }

            currentBaseY -= (lineHeight * 0.5f);
        }
        
        // chat rendering
        lock (ChatMessages) {
            
            var chatTexts = ChatOpen ? ChatHistory : ChatMessages;
            var chatTimers = ChatOpen ? null : ChatTimers;
            
            // iterate from newest to oldest, so rendering from bottom up
            for (int i = chatTexts.Count - 1; i >= 0 && currentBaseY > 0; i--) {
                if (nLines >= 5 && !ChatOpen) {
                    ChatTimers[i] = Math.Max(ChatTimers[i], SJArchipelagoModule.Settings.ChatUI.FadeTime - 0.5f);
                }
                var timer = chatTimers?[i] ?? (SJArchipelagoModule.Settings.ChatUI.FadeTime / 2f);
                var text = chatTexts[i];
                // alpha rises from 0 between 0-0.25s, fades from fadetime-0.5s to fadetime
                var alpha = timer < 0.25f ? timer * 4f : timer > (SJArchipelagoModule.Settings.ChatUI.FadeTime - 0.5f) ? (SJArchipelagoModule.Settings.ChatUI.FadeTime - timer) * 2 : 1f;
                var rise = timer < 0.25f ? timer * 4f : 1f;

                var baseX = GetBaseX(maxWidth);
                var justify = SJArchipelagoModule.Settings.ChatUI.TextAlign == 0 ? new Vector2(0f, rise) : new Vector2(1f, rise);
                var lines = new List<string>();
                
                lines.AddRange(SplitTextToLines(text, true));
                
                var maxX = 0f;
                var maxY = 0f;
                foreach (var line in lines)
                {
                    var lineMeasure = ActiveFont.Measure(line) * scale;
                    maxX = Math.Max(lineMeasure.X, maxX);
                    maxY += lineHeight;
                }

                var bgRenderX = baseX;
                // we need to make an adjustment if right align. (subtract off the width of the text).
                if ((int)SJArchipelagoModule.Settings.ChatUI.TextAlign == 1)
                {
                    bgRenderX -= maxX;
                }
                MDraw.Rect(bgRenderX - margin, currentBaseY - maxY - margin, maxX + margin * 2, maxY + margin * 2, Color.Black * 0.8f * alpha);
                
                for (var lineIndex = lines.Count - 1; lineIndex >= 0; lineIndex--)
                {
                    ActiveFont.Draw(lines[lineIndex], new Vector2(baseX, currentBaseY), justify, Vector2.One * scale, Color.White * alpha);
                    currentBaseY -= lineHeight * (lineIndex == 0 ? 1.25f : 1f) * rise;
                    nLines++;
                }
            }
        }
        
        MDraw.SpriteBatch.End();
    }
    
    public static void Chat(string text) {
        lock (ChatMessages) {
            ChatHistory.Add(text);
            ChatMessages.Add(text);
            ChatTimers.Add(0f);
        }
    }


    private static string CreateLineOf(string lineStr)
    {
        var maxWidth = (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth;
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var line = "";
        while (ActiveFont.Measure(line).X * scale <= maxWidth)
        {
            line += lineStr;
        }

        line = line.Substring(lineStr.Length + 1);
        return line;
    }
    
    private static readonly List<string> AFFIRMATIVE_ANSWERS = new List<string> { "yes", "Yes", "y", "Y", "\"yes\"", "\"Yes\"" };
    public static IEnumerator WarnRoomIDConflict(LoginResult loginResult, string roomID)
    {

        Chat(CreateLineOf("=") +
            "APServer: WARNING: The saved Room ID conflicts with the server Room ID. " +
             "This could mean that you are trying to connect to a different room than the one you connected previously connected to on this save file. " +
             "Are you sure you want to connect? Type \"yes\" if you are certain. Type anything else if you are unsure (aborts the connection).");
        AwaitingInput = true;
        var initialSaveSlot = SaveData.LoadedModSaveDataIndex;
        while (AwaitingInput)
        {
            if (initialSaveSlot != SaveData.LoadedModSaveDataIndex)
            {
                Logger.Warn("SJAP", "This user tried to change the connection while actively connecting. Aborting the connection.");
                Chat("APClient: WARNING: Detected a change in save data. Aborting the connection.");
                APClient.Disconnect();
                AwaitingInput = false;
                yield break;
            }

            yield return null;
        }

        var decision = Buffer;
        Buffer = "";
        if (AFFIRMATIVE_ANSWERS.Contains(decision))
        {
            Logger.Info("SJAP", "User indicated that they want to continue the connection. Attempting to continue the connection.");
            Chat("APClient: Completing Connection.");
            APClient.SetupSession((LoginSuccessful)loginResult, roomID);
        }
        else
        {
            Logger.Info("SJAP", "User indicated that they want to abort the connection. Will not continue.");
            Chat("APClient: Connection Aborted");
            APClient.Disconnect();
        }
        
    }
    
    private const string PATTERN = "[^\\s\"]+|\"[^\"]*\"";
    private static readonly char[] TRIM_CHARS = new char[]{'"'};

    private static void HandleChat(string msg)
    {
        if (msg.Length != 0 && msg[0] == '/')
        {
            var regex = new Regex(PATTERN);
            var matches = regex.Matches(msg);
            var args = matches.Select(match => match.Value.Trim(TRIM_CHARS)).ToArray();
            Logger.Info("SJAP", $"Command with args {args} ran.");
            switch (args[0].ToLowerInvariant()) {
                case "/connect":
                    CMDConnect(args, false);
                    break;
                
                case "/c":
                    CMDConnect(args, false);
                    break;
                
                case "/c-old":
                    CMDConnect(args, true);
                    break;
                
                case "/disconnect":
                    CMDDisconnect(args);
                    break;
                
                case "/dc":
                    CMDDisconnect(args);
                    break;
                
                case "/find":
                    CMDFind(args);
                    break;
                
                case "/changeport":
                    CMDChangePort(args);
                    break;
                
                case "/status":
                    CMDStatus(args);
                    break;
                
                case "/resync":
                    // i hope we dont need this but we do command
                    if (APClient.ResyncAll())
                    {
                        Chat("APClient: Resync Successful. Reload the area to ensure the resyncing is complete.");
                        break;
                    }
                    Chat("APClient: Resync Unsuccessful. You probably exited the save that you were playing.");
                    break;
                
                case "/clear":
                    lock (ChatMessages)
                    {
                        ChatHistory.Clear();
                        ChatMessages.Clear();
                        ChatTimers.Clear();
                    }
                    break;
                
                case "/help":
                    Chat("APClient: Valid commands are: /connect (/c, /c-old), /disconnect (/dc), /changeport, /find, /status, /resync, /clear, /help.");
                    break;

#if DEBUG                
                case "/enable":
                    // debug command
                    var argsEnableItem = args.ToList();
                    argsEnableItem.RemoveAt(0);
                    var enableItem = string.Join(" ", argsEnableItem).Trim();
                    var enableAPWorldID = ItemHandler.GetAPWorldIDFromString(enableItem);
                    SJArchipelagoModule.SaveData.UnrandomizedInteractables.Add(enableAPWorldID);
                    SJArchipelagoModule.SaveData.UnlockedInteractables.Add(enableAPWorldID);
                    break;
                    
                case "/disable":
                    // debug command
                    var argsDisableItem = args.ToList();
                    argsDisableItem.RemoveAt(0);
                    var disableItem = string.Join(" ", argsDisableItem).Trim();
                    var disableAPWorldID = ItemHandler.GetAPWorldIDFromString(disableItem);
                    SJArchipelagoModule.SaveData.UnlockedInteractables.Remove(disableAPWorldID);
                    SJArchipelagoModule.SaveData.UnrandomizedInteractables.Remove(disableAPWorldID);
                    break;
#endif

                default:
                    Chat("APClient: Bad command. Valid commands are: /connect (/c, /c-old), /disconnect (/dc), /changeport, /find, /status, /resync, /clear, /help.");
                    break;
            }
        } else {
            if (APClient.Connected)
            {
                APClient.Say(msg);
            }
            else
            {
                Chat("APClient: You are not connected! Please use /connect while selecting a save file to connect.");
            }
        }
    }

    
    private static void CMDConnect(string[] args, bool legacy)
    {
        APConnData conn;
        if (APClient.Connected)
        {
            Chat("APClient: You're already connected! Use /disconnect to redo the connection.");
            return;
        }
        
        if (SJArchipelagoModule.SaveData == null)
        {
            Chat("APClient: Connection Failed. Please connect after selecting a save file.");
            return;
        }

        if (args.Length != 4 && args.Length != 3 && args.Length != 1)
        {
            Chat("APClient: Connection Failed. The command syntax is /connect [url:port] [slot name] [password(optional)]");
            return;
        }
        
        if (SJArchipelagoModule.SaveData.ConnectionData == null && args.Length is not (3 or 4))
        {
            Chat("APClient: Connection Failed. The saved connection data does not exist. Please type in a full connection.");
            Chat("APClient: The command syntax is /connect [url:port] [slot name] [password(optional)]");
            return;
        }

        if (args.Length == 1)
        {
            conn = APConnData.FromJson(SJArchipelagoModule.SaveData.ConnectionData);
        }
        else
        {
            var uri = args[1];
            var slotName = args[2];
            var password = "";
            if (args.Length == 4)
            {
                password = args[3];
            } 
            conn = new APConnData(uri, slotName, password);
        }
        if (!APClient.ConnectToAPServer(conn, legacy).Successful)
        {
            Chat("APClient: Bad Connect. Parameters are invalid. This could mean the port changed or the server is down. You can run /changeport to change the saved port.");
            Chat("APClient: If you are attempting to connect to an older multiworld (pre v0.6.0), try running /c-old [url:port] [slotname] [password]");
            return;
        }
        return;
    }

    private static void CMDDisconnect(string[] args)
    {
        var result = APClient.Disconnect();
        var chat = result ? "APClient: Disconnected from APServer." : "APClient: You are not connected.";
        Chat(chat);
    }

    
    private static void CMDChangePort(string[] args)
    {
        if (APClient.Connected)
        {
            Chat("APClient: ChangePort Failed: You cannot change your port while you are connected.");
            return;
        }
        
        if (args.Length != 2)
        {
            Chat("APClient: ChangePort Failed: Invalid Parameters. The syntax is /changeport [port]");
            return;
        }
        
        if (SJArchipelagoModule.SaveData == null)
        {
            Chat("APClient: ChangePort Failed. Please connect after selecting a SJ AP save file.");
            return;
        }

        if (SJArchipelagoModule.SaveData.ConnectionData == null)
        {
            Chat("APClient: ChangePort Failed: No connection data found.. Please connect after selecting an SJ AP save file.");
            return;
        }
        var conn = APConnData.FromJson(SJArchipelagoModule.SaveData.ConnectionData);
        var uriParts = conn.Uri.Split(":");
        var url = uriParts[0];
        if (!int.TryParse(args[1], out var port) || port > ushort.MaxValue || port < 0)
        {
            Chat("APClient: ChangePort Failed: The port you entered is not a valid port.");
            return;
        }
        conn.Uri = url + ":" + port;
        Chat($"APClient: Saved new port {port}");
    }

    private static void CMDStatus(string[] args)
    {
        string chat;
        if (APClient.Connected)
        {
            chat = $"Connected to multiworld with Uri: {APClient.Uri}, " +
                   $"Slot Name: {APClient.SlotName}, " +
                   $"UUID: {APClient.UUID}";
        }
        else
        {
            chat = "APClient: You are not connected.";
        }
        
        Chat(chat);
    }

    private static void CMDFind(string[] args)
    {
        if (SJArchipelagoModule.SaveData == null)
        {
            Chat("APClient: /find Failed. Please try again after selecting a SJ AP save file.");
            return;
        }

        if (args.Length <= 1)
        {
            Chat("APClient: /find Failed. The command syntax is /find [Exact Map Name]");
            return;
        }
        
        var argsMapName = args.ToList();
        argsMapName.RemoveAt(0);
        var mapName = string.Join(" ", argsMapName).Trim();
        Logger.Debug("SJAP", $"/Find: Resolved Map Name {mapName}");
        var mapNameSID = MapHandler.MapNametoSID.FirstOrDefault(kv => kv.Key.Equals(mapName, StringComparison.InvariantCultureIgnoreCase));
        mapName = mapNameSID.Key;
        var mapSID = mapNameSID.Value;
        if (string.IsNullOrEmpty(mapSID))
        {
            Chat($"APClient: /Find Failed. Could not find map name {mapName}.");
            return;
        }
        
        if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(mapSID))
        {
            Chat($"APClient: Map {mapName} is disabled.");
            return;
        }

        var mapEntranceSID = SJArchipelagoModule.SaveData.MapSwapMappings.FirstOrDefault(x => x.Value == mapSID).Key;
        long requiredProgressiveDifficulties;
        if (string.IsNullOrEmpty(mapEntranceSID))
        {
            requiredProgressiveDifficulties = MapHandler.GetNeededProgressiveDifficultiesFor(MapHandler.MapData[mapSID]);
            Chat($"APClient: {mapName} is unrandomized. " +
                 $"Requires {requiredProgressiveDifficulties} progressive difficulties (you have {SJArchipelagoModule.SaveData.ProgressiveDifficulties}).");
            return;
        }
        var entranceMap = MapHandler.MapData[mapEntranceSID];
        requiredProgressiveDifficulties = MapHandler.GetNeededProgressiveDifficultiesFor(entranceMap);
        Chat($"APClient: {mapName} is at {entranceMap.Name}. " +
             $"Requires {requiredProgressiveDifficulties} progressive difficulties (you have {SJArchipelagoModule.SaveData.ProgressiveDifficulties}).");

    }
}


