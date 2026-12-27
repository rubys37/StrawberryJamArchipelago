using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.MessageLog.Parts;
using Celeste.Mod.SJArchipelago.Items;
using Celeste.Mod.SJArchipelago.Maps;
using Celeste.Mod.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Monocle;
using MDraw = Monocle.Draw;
using MonoMod.Cil;
using APColor = Archipelago.MultiClient.Net.Models.Color;
using Color = Microsoft.Xna.Framework.Color;

namespace Celeste.Mod.SJArchipelago.Archipelago;

// TO BE CLEAR: I DID NOT WRITE THE BASE OF THIS CODE
// I adopted this from rhelmot's bingoclient. There are some (a lot of) modifications to make it a bit (much) more thorough.
// I wrote these disclaimers when I had not modified it extensively. Now, I have.
// There are still some parts in here that are just her code, but most of this is mine at this point aaaaagh.
// https://github.com/rhelmot/CelesteBingoClient/blob/main/BingoClient/BingoChat.cs


public class ChatMessage
{
    public List<ChatMessagePart> MessageParts;
    public float Timer;
    public bool Visible;
    private bool isSplit;
    private List<List<int>> lineIndexes;
    public List<List<ChatMessagePart>> Lines => GetLines();
    // these are some improvements you can make by caching the lines, but im tired
    // TODO
    private int oldWidth;
    private int oldFontSize;
    
    public ChatMessage(List<ChatMessagePart> chatMessageParts)
    {
        MessageParts = chatMessageParts;
        Timer = 0f;
        Visible = true;
    }
    
    public class ChatMessagePart
    {
        public string MessageFragment;
        public Color PartColor;
        
        public int Length => MessageFragment.Length;
        
        public ChatMessagePart(string fragment, Color? color = null)
        {
            MessageFragment = fragment;
            PartColor = color ?? Color.White;
        }
        
        public static ChatMessagePart FromAPMessagePart(MessagePart part)
        {
            var fragment = part.Text;
            var color = APColorToXNAColor(part.Color);
            return new ChatMessagePart(fragment, color);
        }

        public ChatMessagePart[] Split(int index)
        {
            if (index >= MessageFragment.Length)
            {
                return new ChatMessagePart[] { this };
            }
            var messageFragment1 = MessageFragment[..index];
            var messageFragment2 = MessageFragment[index..];
            return new ChatMessagePart[] { new ChatMessagePart(messageFragment1, PartColor), new ChatMessagePart(messageFragment2, PartColor) };
        }

        private static Color APColorToXNAColor(APColor color)
        {
            return new Color(color.R, color.G, color.B);
        }
    }

    public void Split()
    {
        var maxLineWidth = (int)SJArchipelagoModule.Settings.ChatUI.ChatWidth;
        var fontSize = (int)SJArchipelagoModule.Settings.ChatUI.FontSize;
        if (isSplit && maxLineWidth == oldWidth && fontSize == oldFontSize)
        {
            return;
        }

        oldFontSize = fontSize;
        oldWidth = maxLineWidth;
        
        // so. we can find the indices of main text to split at.
        // then we iterate through the text parts. when the current message parts addition to the
        // overall number of indices would exceed the index, stop, we found the part to split in.
        // split at the current index. remove the old message part and add the new message parts in.
        // add a newline before the final message index added.
        // remove the split index, repeat until all indices have been iterated through.
        var fullText = ToString();
        var splitIndices = APChat.FindLineSubstrings(fullText);
        lineIndexes = new List<List<int>>();
        var startLineIndex = 0;
        while (splitIndices.Count != 0)
        {
            // i would rather write the bee movie script word by word on paper than write this function.
            // and i know that 5 hours from now im going to have to debug it.
            // why do i do these things for free.
            // hi me from 5 hours ago. it worked flawlessly first try. you should be proud tbh.
            // nevermind.
            
            var splitInPart = 0;
            var indexToSplit = splitIndices[0];
            while (indexToSplit - MessageParts[splitInPart].Length > 0)
            {
                indexToSplit -= MessageParts[splitInPart].Length;
                splitInPart++;
            }
            var splitParts = MessageParts[splitInPart].Split(indexToSplit);
            MessageParts.RemoveAt(splitInPart);
            MessageParts.InsertRange(splitInPart, splitParts);

            var lineIndices = Enumerable.Range(startLineIndex, splitInPart + 1 - startLineIndex).ToList();
            lineIndexes.Add(lineIndices);
            startLineIndex = splitInPart + 1;
            splitIndices.RemoveAt(0);
        }

        var finalLineIndices = Enumerable.Range(startLineIndex, MessageParts.Count - startLineIndex).ToList();
        lineIndexes.Add(finalLineIndices);
        isSplit = true;
        // GET ME OUT OF HERE
    }

    public List<ChatMessagePart> GetLine(int index)
    {
        Split();
        if (index >= lineIndexes.Count)
        {
            throw new IndexOutOfRangeException($"Line index {index} does not exist.");
        }

        var line = new List<ChatMessagePart>();
        foreach (var chatMessageIndex in lineIndexes[index])
        {
            line.Add(MessageParts[chatMessageIndex]);
        }

        return line;
    }

    public string GetLineIndexString(int index)
    {
        var line = GetLine(index);
        return string.Join("", line.Select(part => part.MessageFragment));
    }

    public List<List<ChatMessagePart>> GetLines()
    {
        Split();
        var lines = new List<List<ChatMessagePart>>();
        for (int i = 0; i < lineIndexes.Count; i++)
        {
            lines.Add(GetLine(i));
        }

        return lines;
    }

    public static ChatMessage FromAPMessage(LogMessage msg)
    {
        var parts = msg.Parts.Select(ChatMessagePart.FromAPMessagePart).ToList();
        return new ChatMessage(parts);
    }
    
    public static ChatMessage FromString(string msg)
    {
        var parts = new List<ChatMessagePart> { new ChatMessagePart(msg) };
        return new ChatMessage(parts);
    }

    public override string ToString()
    {
        var messageStrings = MessageParts.Select(part => part.MessageFragment);
        return string.Join("", messageStrings);
    }
}

public class APChat {
    private static List<ChatMessage> ChatMessages = new List<ChatMessage>();
    private static List<ChatMessage> ChatHistory = new List<ChatMessage>();

    private static int[] LINE_HEIGHTS = [20, 28, 33, 40];
    private static int[] MARGINS = [2, 2, 3, 3];
    
    public static bool ChatOpen;
    private static string Buffer = "";
    private static bool Underscore;
    private static float UnderscoreCounter;
    private static bool InhibitOne;
    private static int ConsumeEscape = 0;

    private static bool AwaitingInput = false;
    private static bool WarnCoroutineActive = false;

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
        if (!cursor.TryGotoNext(MoveType.After, insn => insn.MatchCall(typeof(MInput), "Update"))) 
        {
            throw new Exception("Could not find patch point");
        }

        cursor.EmitDelegate(Update);
    }

    private static bool gameSawNothing;
    private static void Update() 
    {
        if (gameSawNothing) {
            UneatInput();
        }

        if (ChatOpen) 
        {
            EatInput();
        }
        gameSawNothing = ChatOpen;
        
        lock (ChatMessages)
        {
            for (var currentIndex = 0; currentIndex < ChatMessages.Count; currentIndex++)
            {
                var currentMessage = ChatMessages[currentIndex];
                currentMessage.Timer += Engine.RawDeltaTime;
                if (!(currentMessage.Timer > SJArchipelagoModule.Settings.ChatUI.FadeTime))
                {
                    continue;
                }
                ChatMessages.RemoveAt(currentIndex);
                currentIndex--;
            }
        }

        if (ChatOpen) 
        {
            if (MInput.Keyboard.Released(Keys.Escape)) 
            {
                InhibitOne = true;
                Engine.Scene.OnEndOfFrame += () => {
                    TextInput.OnInput -= OnInput;
                    ChatOpen = false;
                    InhibitOne = false;
                };
                ConsumeEscape = 2;
            }
        } 
        else 
        {
            if (SJArchipelagoModule.Settings.OpenChat.Pressed &&
                !Engine.Commands.Open &&
                !IsInappropriateTimeForMenu()) 
            {
                TextInput.OnInput += OnInput;
                ChatOpen = true;
                InhibitOne = true;
                Engine.Scene.OnEndOfFrame += () => InhibitOne = false;
            }
        }

        UnderscoreCounter += Engine.RawDeltaTime;
        while (UnderscoreCounter >= 0.5f) 
        {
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
        for (var i = 0; i < 4; i++) 
        {
            personalGamepads[i] = MInput.GamePads[i].CurrentState;
        }
        MInput.UpdateNull();
    }

    private static void UneatInput()
    {
        MInput.Keyboard.PreviousState = personalKeyboard;
        MInput.Mouse.PreviousState = personalMouse;
        for (var i = 0; i < 4; i++) 
        {
            MInput.GamePads[i].PreviousState = personalGamepads[i];
        }
    }

    private static void OnInput(char ch) 
    {
        if (InhibitOne) 
        {
            InhibitOne = false;
            return;
        }

        if (!ChatOpen) 
        {
            return;
        }
        
        Underscore = false;
        UnderscoreCounter = 0f;
        switch (ch)
        {
            case '\r':
            case '\n':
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
                
            case '\b':
                if (Buffer.Length > 0)
                {
                    var deleteTo = Buffer.Length - 1;
                    if (personalKeyboard.IsKeyDown(Keys.LeftControl))
                    {
                        var indexOfSpace = Buffer.LastIndexOf(' ');
                        if (indexOfSpace == -1)
                        {
                            indexOfSpace = 0;
                        }

                        deleteTo = indexOfSpace;
                    }
                    Buffer = Buffer[..deleteTo];
                }
                break;
            
            case (char)22:
                Buffer += TextInput.GetClipboardText();
                return;
            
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
               (Engine.Scene is Level lv && (lv.Paused && !lv.PauseMainMenuOpen)) ||
               Engine.Scene.Entities.FindFirst<ButtonConfigUI>() != null ||
               Engine.Scene.Entities.FindFirst<KeyboardConfigUI>() != null ||
               ChatOpen;
    }

    private static List<string> SplitPromptTextToLines(string text)
    {
        // takes in prompt text. strips "> " off the front. does line splitting. adds back and returns.
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var customWidth = (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth - 40f - ActiveFont.Measure("> ").X * scale;
        text = text[2..];
        var lineSubstrings = FindLineSubstrings(text, customMaxWidth: customWidth);
        var lines = new List<string>();
        var oldSubstringIndex = 0;
        foreach (var substringIndex in lineSubstrings)
        {
            lines.Add(text[oldSubstringIndex..substringIndex]);
            oldSubstringIndex = substringIndex;
        }
        lines.Add(text[oldSubstringIndex..]);
        lines[0] = "> " + lines[0];
        return lines;
    }

    internal static List<int> FindLineSubstrings(string text, int startIndex = 0, float customMaxWidth = 0f)
    {
        var maxLineWidth = customMaxWidth != 0f ? customMaxWidth : (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth - 40f;
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var splitIndices = new List<int>();
        var indexToSplit = SplitSingleLineOffText(text, maxLineWidth, scale, startIndex);
        while (indexToSplit != -1)
        {
            splitIndices.Add(indexToSplit);
            startIndex = indexToSplit;
            indexToSplit = SplitSingleLineOffText(text, maxLineWidth, scale, startIndex);
        } 
        // bang
        return splitIndices;
    }

    private static int SplitSingleLineOffText(string text, float maxLineWidth, float scale, int startIndex)
    {
        // i feel like it's important to document exactly what this is intended to do.
        // it tries to split off the first section of text that does not exceed maxLineWidth in size.
        // it does this by trying to split at spaces. if it gets the index of the space, it will return the
        // zero based index of the charactaer after the space. the returned index is intended to be the initial index of the remaining str.
        // if it cannot find a space, it will return the index of the last index before maxWidth is exceeded.
        if (ActiveFont.Measure(text[startIndex..].TrimEnd()).X * scale <= maxLineWidth)
        {
            return -1;
        }

        var previousIndex = -1;
        var indexSpace = text.IndexOf(' ', startIndex);
        while (indexSpace != -1)
        {
            // explicitly, this does not include the space.
            var subtext = text[startIndex..indexSpace];
            var subtextWidth = ActiveFont.Measure(subtext).X * scale;
            if (subtextWidth <= maxLineWidth)
            {
                // index of the next character after the space.
                previousIndex = indexSpace + 1;
                // we need to do +2 for this. one to point to next char, one to make sure its inclusive.
                indexSpace = text.IndexOf(' ', indexSpace + 1);
                continue;
            }

            break;
        }
        
        if (previousIndex == -1)
        {
            // in this case, we have to manual split.
            var index = startIndex;
            var subtextWidth = 0f;
            while (subtextWidth <= maxLineWidth)
            {
                index++;
                var subtext = text[startIndex..index];
                subtextWidth = ActiveFont.Measure(subtext).X * scale;
            }
            // remember, index is uninclousive, so we force it inclusive by subtracting 1.
            return index - 1 >= 0 ? index - 1 : index;
        }
        
        return previousIndex;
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
            var promptLines = SplitPromptTextToLines(prompt);
            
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
                var promptLineWidth = ActiveFont.Measure(line).X * scale;
                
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
                    var underscoreX = promptLines.Count != 1 ? promptX + promptLineWidth + indentWidth : promptX + promptLineWidth;
                    ActiveFont.DrawOutline(uch, new Vector2(underscoreX, currentBaseY), new Vector2(0f, 1f), Vector2.One * scale, Color.White, 2f, Color.Black);
                }

                currentBaseY -= lineHeight;
            }

            currentBaseY -= (lineHeight * 0.5f);
        }
        
        // chat rendering
        lock (ChatMessages) {
            
            var activeChatMessages = ChatOpen ? ChatHistory : ChatMessages;
            
            // iterate from newest to oldest, so rendering must happen from bottom up
            for (int i = activeChatMessages.Count - 1; i >= 0 && currentBaseY > 0; i--) {
                if (nLines >= 5 && !ChatOpen) {
                    ChatMessages[i].Timer = Math.Max(ChatMessages[i].Timer, SJArchipelagoModule.Settings.ChatUI.FadeTime - 0.5f);
                }
                var timer = ChatOpen ? (SJArchipelagoModule.Settings.ChatUI.FadeTime / 2f) : ChatMessages[i].Timer;
                var currentChatMessage = activeChatMessages[i];
                if (!currentChatMessage.Visible)
                {
                    continue;
                }
                
                // alpha rises from 0 between 0-0.25s, fades from fadetime-0.5s to fadetime
                var alpha = timer < 0.25f ? timer * 4f : timer > (SJArchipelagoModule.Settings.ChatUI.FadeTime - 0.5f) ? (SJArchipelagoModule.Settings.ChatUI.FadeTime - timer) * 2 : 1f;
                var rise = timer < 0.25f ? timer * 4f : 1f;

                var baseX = GetBaseX(maxWidth);
                var justify = SJArchipelagoModule.Settings.ChatUI.TextAlign == 0 ? new Vector2(0f, rise) : new Vector2(1f, rise);
                // var lines = new List<MessagePart>();
                
                var maxX = 0f;
                var maxY = 0f;
                
                for (var j = 0; j < currentChatMessage.Lines.Count; j++)
                {
                    var lineMeasure = ActiveFont.Measure(currentChatMessage.GetLineIndexString(j).TrimEnd()) * scale;
                    maxX = Math.Max(lineMeasure.X, maxX);
                    maxY += lineHeight;
                }

                var bgRenderX = baseX;
                // we need to make an adjustment if right align. (subtract off the width of the text).
                if ((int)SJArchipelagoModule.Settings.ChatUI.TextAlign == 1)
                {
                    bgRenderX -= maxX;
                }

                var transparency = SJArchipelagoModule.Settings.ChatUI.BackgroundTransparency == 10 ? 1f : SJArchipelagoModule.Settings.ChatUI.BackgroundTransparency * 0.1f;
                
                // TODO: fix the rectangle not rising bug
                MDraw.Rect(bgRenderX - margin, currentBaseY - maxY - margin, maxX + margin * 2, maxY + margin * 2, Color.Black * transparency * alpha);
                
                for (var lineIndex = currentChatMessage.Lines.Count - 1; lineIndex >= 0; lineIndex--)
                {
                    var cursor = 0f;
                    var currentLine = currentChatMessage.GetLine(lineIndex);
                    var currentPartIndex = 0;
                    foreach (var messagePart in currentLine)
                    {
                        var messageText = currentPartIndex == currentLine.Count -1 ? messagePart.MessageFragment.TrimEnd() : messagePart.MessageFragment;
                        
                        ActiveFont.Draw(
                            messageText, 
                            new Vector2(baseX + cursor, currentBaseY), 
                            justify, 
                            Vector2.One * scale, 
                            messagePart.PartColor * alpha);
                        cursor += ActiveFont.Measure(messagePart.MessageFragment).X * scale;
                        currentPartIndex++;
                    }
                    currentBaseY -= lineHeight * (lineIndex == 0 ? 1.25f : 1f) * rise;
                    nLines++;
                }
            }
        }
        
        MDraw.SpriteBatch.End();
    }
    
    public static void Chat(ChatMessage chatMessage) {
        lock (ChatMessages) {
            ChatHistory.Add(chatMessage);
            ChatMessages.Add(chatMessage);
        }
    }

    public static void ChatSimple(string text)
    {
        var chatMessage = ChatMessage.FromString(text);
        Chat(chatMessage);
    }
    
    // attempts to capture a color group in the format ((COLOR_XXXXX!START)) MESSAGE HERE ((COLOR_XXXXX!END))
    private static string COLOR_PATTERN = "\\(\\((COLOR_[^!]*?)\\!START\\)\\)(.*?)\\(\\((\\1)\\!END\\)\\)";
    private static readonly Regex COLOR_PATTERN_REGEX = new Regex(COLOR_PATTERN);
    private static readonly Dictionary<string, Color> TAG_TO_COLOR = new Dictionary<string, Color>()
    {
        { "COLOR_APCLIENT", Color.LightBlue },
        { "COLOR_WARN", Color.Bisque },
        { "COLOR_ERROR", Color.LightCoral}
    };
    public static void ChatAnnotated(string text)
    {
        var chatMessage = new ChatMessage(new List<ChatMessage.ChatMessagePart>());
        while (!string.IsNullOrEmpty(text))
        {
            var colorTag = COLOR_PATTERN_REGEX.Match(text);
            if (!colorTag.Success)
            {
                chatMessage.MessageParts.Add(new ChatMessage.ChatMessagePart(text));
                break;
            }

            if (colorTag.Index != 0)
            {
                var lengthToNextTag = colorTag.Index;
                chatMessage.MessageParts.Add(new ChatMessage.ChatMessagePart(text.Substring(0, lengthToNextTag)));
                text = text.Substring(lengthToNextTag);
                continue; 
            }

            var colorID = colorTag.Groups[1].Value;
            
            if (colorTag.Groups[3].Value != colorID)
            {
                // if this hits, it means that i messed up.
                throw new FormatException($"The color coded text {colorTag.Value} has no associated close.");
            }
            
            var subText = colorTag.Groups[2].Value;
            var color = TAG_TO_COLOR.GetValueOrDefault(colorID, Color.White);
            chatMessage.MessageParts.Add(new ChatMessage.ChatMessagePart(subText, color));
            text = text.Substring(colorTag.Length);
        }
        Chat(chatMessage);
    }

    public static void ChatFromAPMessage(LogMessage apMessage)
    {
        var message = ChatMessage.FromAPMessage(apMessage);
        if (SJArchipelagoModule.Settings.ChatUI.APMessageVisibility == SJArchipelagoModuleSettings.ChatUIMenu.APMessageVisibilityEnum.Slot)
        {
            switch (apMessage)
            {
                case ItemSendLogMessage msg:
                    if (!msg.IsReceiverTheActivePlayer && !msg.IsSenderTheActivePlayer)
                    {
                        message.Visible = false;
                    }
                    
                    break;
                
                case PlayerSpecificLogMessage msg:
                    if (!msg.IsActivePlayer)
                    {
                        message.Visible = false;
                    }

                    break;
            }
        }
        
        Chat(message);
    }

    private static string CreateLineOf(string lineStr)
    {
        var maxWidth = (float)SJArchipelagoModule.Settings.ChatUI.ChatWidth - 40f;
        var scale = SJArchipelagoModule.Settings.ChatUI.FontScale;
        var line = "";
        while (ActiveFont.Measure(line).X * scale <= maxWidth)
        {
            line += lineStr;
        }

        line = line[2..];
        return line;
    }
    
    private static readonly List<string> AFFIRMATIVE_ANSWERS = new List<string> { "yes", "Yes", "y", "Y", "\"yes\"", "\"Yes\"" };

    public class WarnEntity : Entity
    {
        public WarnEntity() : base()
        {
            Tag = (int)Tags.Global | (int)Tags.Persistent;
        }

        public override void Removed(Scene scene)
        {
            base.Removed(scene);
            if (!WarnCoroutineActive)
            {
                return;
            }
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_RoomIDConflictSceneChange"));
            APClient.Disconnect();
            AwaitingInput = false;
            WarnCoroutineActive = false;
        }
        
        public override void SceneEnd(Scene scene)
        {
            base.SceneEnd(scene);
            if (!WarnCoroutineActive)
            {
                return;
            }
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_RoomIDConflictSceneChange"));
            APClient.Disconnect();
            AwaitingInput = false;
            WarnCoroutineActive = false;
        }
    }
    public static IEnumerator WarnRoomIDConflict(LoginResult loginResult, string roomID, Action callback)
    {
        WarnCoroutineActive = true;
        
        ChatSimple(CreateLineOf("="));
        ChatAnnotated(Dialog.Get("SJArchipelago_Chat_RoomIDConflictWarning"));
        AwaitingInput = true;
        var initialSaveSlot = SaveData.LoadedModSaveDataIndex;
        while (AwaitingInput)
        {
            if (initialSaveSlot != SaveData.LoadedModSaveDataIndex)
            {
                Logger.Error("SJAP", "This user tried to change the save data while actively connecting. Aborting the connection.");
                ChatAnnotated(Dialog.Get("SJArchipelago_Chat_SaveDataChangeWhileConnectingWarning"));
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
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_CompletingConnection"));
            APClient.SetupSession((LoginSuccessful)loginResult, roomID);
        }
        else
        {
            Logger.Info("SJAP", "User indicated that they want to abort the connection. Will not continue.");
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_AbortingConnection"));
            APClient.Disconnect();
        }

        WarnCoroutineActive = false;
        callback();
    }
    
    private const string ARG_PATTERN = "[^\\s\"]+|\"[^\"]*\"";
    private static readonly Regex ARG_REGEX = new Regex(ARG_PATTERN);
    private static readonly char[] TRIM_CHARS = new char[]{'"'};

    private static void HandleChat(string msg)
    {
        if (msg.Length != 0 && msg[0] == '/')
        {
            var matches = ARG_REGEX.Matches(msg);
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
                        ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ResyncSuccessful"));
                        break;
                    }
                    ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ResyncUnsuccessful"));
                    break;
                
                case "/clear":
                    lock (ChatMessages)
                    {
                        ChatHistory.Clear();
                        ChatMessages.Clear();
                    }
                    break;
                
                case "/help":
                    ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Help"));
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
                    ChatAnnotated(Dialog.Get("SJArchipelago_Chat_BadCommand"));
                    break;
            }
        } else {
            if (APClient.Connected)
            {
                APClient.Say(msg.Trim());
            }
            else
            {
                ChatAnnotated(Dialog.Get("SJArchipelago_Chat_CannotSendNotConnected"));
            }
        }
    }

    
    private static void CMDConnect(string[] args, bool legacy)
    {
        APConnData conn;
        if (APClient.Connected)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_AlreadyConnected"));
            return;
        }
        
        if (SJArchipelagoModule.SaveData == null)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_NoSaveData"));
            return;
        }

        if (args.Length != 4 && args.Length != 3 && args.Length != 1)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_SyntaxError"));
            return;
        }
        
        if (SJArchipelagoModule.SaveData.ConnectionData == null && args.Length is not (3 or 4))
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_NoSavedConnection1"));
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_NoSavedConnection2"));
            return;
        }

        if (args.Length == 1)
        {
            conn = APConnData.FromJson(SJArchipelagoModule.SaveData.ConnectionData);
            var attemptConnStr = Dialog.Get("SJArchipelago_Chat_Connect_From_Stored_Data");
            attemptConnStr = string.Format(attemptConnStr, conn.Uri, conn.SlotName);
            ChatAnnotated(attemptConnStr);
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

        var connResult = APClient.ConnectToAPServer(conn, legacy);
        if (!connResult.Successful)
        {
            var connFailure = (LoginFailure)connResult;
            var initialDialog = Dialog.Get("SJArchipelago_Chat_Connect_FailedConnectionInitial");
            initialDialog = string.Format(initialDialog, string.Join(", ", connFailure.Errors));
            ChatAnnotated(initialDialog);

            if (connFailure.ErrorCodes.Contains(ConnectionRefusedError.InvalidGame))
            {
                ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Connect_FailedConnectionInvalidGame"));
            }
            
            return;
        }
        return;
    }

    private static void CMDDisconnect(string[] args)
    {
        var result = APClient.Disconnect();
        var chat = result ? 
            Dialog.Get("SJArchipelago_Chat_Disconnect_Successful") : 
            Dialog.Get("SJArchipelago_Chat_Disconnect_Unsuccessful");
        ChatAnnotated(chat);
    }
    
    private static void CMDChangePort(string[] args)
    {
        if (APClient.Connected)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ChangePort_ErrorConnected"));
            return;
        }
        
        if (args.Length != 2)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ChangePort_ErrorSyntax"));
            return;
        }
        
        if (SJArchipelagoModule.SaveData == null)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ChangePort_ErrorNoSaveData"));
            return;
        }

        if (SJArchipelagoModule.SaveData.ConnectionData == null)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ChangePort_ErrorNoSavedConnectionData"));
            return;
        }
        var conn = APConnData.FromJson(SJArchipelagoModule.SaveData.ConnectionData);
        var uriParts = conn.Uri.Split(":");
        var url = uriParts[0];
        if (!int.TryParse(args[1], out var port) || port > ushort.MaxValue || port < 0)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_ChangePort_ErrorInvalidPort"));
            return;
        }
        conn.Uri = url + ":" + port;
        SJArchipelagoModule.SaveData.ConnectionData = conn.ToString();
        ChatAnnotated(string.Format(Dialog.Get("SJArchipelago_Chat_ChangePort_Success"), port));
    }

    private static void CMDStatus(string[] args)
    {
        string chat;
        if (APClient.Connected)
        {
            chat = string.Format(
                Dialog.Get("SJArchipelago_Chat_Status_Connected"), 
                APClient.Uri,
                APClient.SlotName,
                APClient.UUID);
        }
        else
        {
            chat = Dialog.Get("SJArchipelago_Chat_Status_NotConnected");
        }
        
        ChatAnnotated(chat);
    }

    private static void CMDFind(string[] args)
    {
        string chat;
        if (SJArchipelagoModule.SaveData == null)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Find_ErrorNoSaveData"));
            return;
        }

        if (args.Length <= 1)
        {
            ChatAnnotated(Dialog.Get("SJArchipelago_Chat_Find_ErrorSyntax"));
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
            chat = string.Format(Dialog.Get("SJArchipelago_Chat_Find_ErrorNoMapNameFound"), mapName);
            ChatAnnotated(chat);
            return;
        }
        
        if (!SJArchipelagoModule.SaveData.AllowedMapSIDs.Contains(mapSID))
        {
            chat = Dialog.Get("SJArchipelago_Chat_Find_Disabled");
            chat = string.Format(chat, mapName);
            ChatAnnotated(chat);
            return;
        }

        var mapEntranceSID = SJArchipelagoModule.SaveData.MapSwapMappings.FirstOrDefault(x => x.Value == mapSID).Key;
        if (SJArchipelagoModule.SaveData.MapProgressionType == 0)
        {
            if (string.IsNullOrEmpty(mapEntranceSID))
            { 
                chat = Dialog.Get("SJArchipelago_Chat_Find_Unrandomized");
                chat = string.Format(chat, mapName);
                ChatAnnotated(chat);
                return;
            }
            var entranceMap = MapHandler.MapData[mapEntranceSID];
            chat = Dialog.Get("SJArchipelago_Chat_Find_Randomized");
            chat = string.Format(chat, mapName, entranceMap.Name);
            ChatAnnotated(chat);
            return;
        }
        
    }
}


