using System;
using System.Collections.Generic;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.MapMods;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Monocle;
using MDraw = Monocle.Draw;
using MonoMod.Cil;

namespace Celeste.Mod.SJArchipelago.Archipelago;

// TO BE CLEAR: I DID NOT THE BASE OF THIS CODE
// I adopted this from rhelmot's bingoclient. There are some modifications to make it a little bit better.
// https://github.com/rhelmot/CelesteBingoClient/blob/main/BingoClient/BingoChat.cs

public class APChat {
    private static List<string> ChatMessages = new List<string>();
    private static List<string> ChatHistory = new List<string>();
    private static List<float> ChatTimers = new List<float>();

    public static bool ChatOpen;
    private static string Buffer = "";
    private static bool Underscore;
    private static float UnderscoreCounter;
    private static bool InhibitOne;
    private static int ConsumeEscape = 0;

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
    
    private static void HookUpdateEarly(ILContext il) {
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
                !Engine.Commands.Open) {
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
    private static void EatInput() {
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
        if (ch == '\r' || ch == '\n') {
            if (Buffer != "") {
                HandleChat(Buffer);
                Buffer = "";
            }
        } else if (ch == '\b') {
            if (Buffer.Length > 0) {
                Buffer = Buffer.Substring(0, Buffer.Length - 1);
            }
        } else if (!char.IsControl(ch)) {
            Buffer += ch;
        }
    }

    private static void Render(On.Monocle.Engine.orig_RenderCore orig, Engine self) {
        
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

        var currentBase = 1080f - 50f;
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var maxWidth = (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth;
        var nLines = 0;
        lock (ChatMessages) {
            var chatTexts = ChatOpen ? ChatHistory : ChatMessages;
            var chatTimers = ChatOpen ? null : ChatTimers;
            for (int i = chatTexts.Count - 1; i >= 0 && currentBase > 0; i--) {
                if (nLines >= 5 && !ChatOpen) {
                    ChatTimers[i] = Math.Max(ChatTimers[i], SJArchipelagoModule.Settings.ChatUI.FadeTime - 0.5f);
                }
                var timer = chatTimers?[i] ?? (SJArchipelagoModule.Settings.ChatUI.FadeTime / 2f);
                var text = chatTexts[i];
                var alpha = timer < 0.25f ? timer * 4f : timer > (SJArchipelagoModule.Settings.ChatUI.FadeTime - 0.5f) ? (SJArchipelagoModule.Settings.ChatUI.FadeTime - timer) * 2 : 1f;
                var rise = timer < 0.25f ? timer * 4f : 1f;

                var textSize = ActiveFont.Measure(text) * scale;
                var lines = new List<string>();
                if (textSize.X > maxWidth - 40f) {
                    while (!string.IsNullOrEmpty(text)) {
                        var textSplit = new List<string>(text.Split(' '));
                        textSplit.Reverse();
                        text = "";
                        while (textSplit.Count > 0) {
                            var maybetext = text + ' ' + textSplit[textSplit.Count - 1];
                            if (ActiveFont.Measure(maybetext).X * scale > maxWidth - 40f) {
                                break;
                            }
                            text = maybetext;
                            textSplit.RemoveAt(textSplit.Count - 1);
                        }

                        if (text == "") {
                            text = textSplit[textSplit.Count - 1];
                            textSplit.RemoveAt(textSplit.Count - 1);
                        }

                        lines.Add(text);
                        textSplit.Reverse();
                        text = string.Join(" ", textSplit);
                    }
                } else {
                    lines.Add(text);
                }

                for (var j = lines.Count - 1; j >= 0; j--) {
                    ActiveFont.DrawOutline(lines[j], new Vector2(1920f - 20, currentBase), new Vector2(1f, rise), Vector2.One * scale, Color.White * alpha, 2f, Color.Black * alpha);
                    currentBase -= textSize.Y * (j == 0 ? 1.1f : 0.9f) * rise;
                    nLines++;
                }
            }
        }

        if (ChatOpen) {
            var uch = Underscore ? "_" : "";
            var prompt = "> " + Buffer;
            var width = ActiveFont.Measure(prompt).X * scale;
            if (width > maxWidth - 20f) {
                ActiveFont.DrawOutline(prompt, new Vector2(1920f - 10f, 1080f - 10f), new Vector2(1f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                ActiveFont.DrawOutline(uch, new Vector2(1920f - 10f, 1080f - 10f), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
            } else {
                ActiveFont.DrawOutline(prompt, new Vector2(1930 - maxWidth, 1080f - 10f), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                ActiveFont.DrawOutline(uch, new Vector2(1930 - maxWidth + width, 1080f - 10f), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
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
    
    private static void HandleChat(string msg)
    {
        if (msg.Length != 0 && msg[0] == '/') {
            var args = msg.Split(' ');
            switch (args[0]) {
                case "/connect":
                    CMDConnect(args);
                    break;
                
                case "/changeport":
                    CMDChangePort(args);
                    break;
                
                case "/disconnect":
                    APClient.Disconnect();
                    break;
                
                case "/resync":
                    // i hope we dont need this but we do command
                    APClient.ResyncItems();
                    APClient.ResyncLocations();
                    MapEntranceMod.MapUnlockHandler();
                    break;

#if DEBUG                
                case "/enable":
                    // debug command
                    var enableItem = args[1];
                    var enableAPWorldID = ItemHandler.GetAPWorldIDFromString(enableItem);
                    SJArchipelagoModule.SaveData.UnlockedInteractables.Add(enableAPWorldID);
                    break;
                    
                case "/disable":
                    // debug command
                    var disableItem = args[1];
                    var disableAPWorldID = ItemHandler.GetAPWorldIDFromString(disableItem);
                    SJArchipelagoModule.SaveData.UnlockedInteractables.Remove(disableAPWorldID);
                    break;
#endif

                default:
                    Chat("APClient: Bad command. Valid commands are: /connect, /disconnect, /changeport, /resync");
                    break;
            }
        } else {
            Chat(msg);
        }
    }

    
    private static void CMDConnect(string[] args)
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
        if (!APClient.ConnectToAPServer(conn).Successful)
        {
            Chat("APClient: Bad Connect. Parameters are invalid. This could mean the port changed or the server is down. You can run /port to change the saved port.");
            return;
        }
        return;
    }

    
    private static void CMDChangePort(string[] args)
    {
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
        var portStr = uriParts[1];
        if (!int.TryParse(args[1], out var port) || port > short.MaxValue || port < 0)
        {
            Chat("APClient: ChangePort Failed: The port you entered is not a valid port.");
        }
        conn.Uri = url + ":" + port;
        Chat($"APClient: Saved new port {port}");
    }
}