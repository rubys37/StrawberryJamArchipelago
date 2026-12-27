using Microsoft.Xna.Framework.Input;

namespace Celeste.Mod.SJArchipelago;

public class SJArchipelagoModuleSettings : EverestModuleSettings
{
    [SettingSubMenu]
    public class JournalMenu
    {
        public bool ShowInLogicLocationsAsYellow { get; set; } = true;
        public bool ShowHintedInLogicLocationsAsPurple { get; set; } = true;
        [SettingSubText("SJArchipelago_ModSettings_Bool_AddGymsToDifficultyJournal")]
        public bool AddGymsToDifficultyJournal { get; set; } = true;
        [SettingSubText("SJArchipelago_ModSettings_Bool_AddHeartsidesToDifficultyJournal")]
        public bool AddHeartsidesToDifficultyJournal { get; set; } = true;
    }

    public JournalMenu Journal { get; set; } = new();
    
    [SettingSubMenu]
    public class ChatUIMenu
    {
        public enum APMessageVisibilityEnum
        {
            Slot,
            All
        }
        
        public enum ChatWidthEnum
        {
            Tiny = 480,
            Small = 640,
            Medium = 960,
            Large = 1280,
            Full = 1920
        }
        
        public enum FontSizeEnum
        {
            Tiny,
            Small,
            Medium,
            Large,
        }

        public enum ChatPositionEnum
        {
            Left,
            Right
        }

        public enum TextAlignEnum
        {
            Left,
            Right
        }

        [SettingSubText("SJArchipelago_ModSettings_Enum_APMessageVisibility")]
        public APMessageVisibilityEnum APMessageVisibility { get; set; } = APMessageVisibilityEnum.All;

        [SettingRange(min: 2, max: 20)] 
        public int FadeTime { get; set; } = 5;
        public FontSizeEnum FontSize { get; set; } = FontSizeEnum.Medium;
        [SettingRange(min: 0, max: 10)]
        public int BackgroundTransparency { get; set; } = 8;
        public ChatWidthEnum ChatWidth { get; set; } = ChatWidthEnum.Medium;
        public ChatPositionEnum ChatPosition { get; set; } = ChatPositionEnum.Left;
        public TextAlignEnum TextAlign { get; set; } = TextAlignEnum.Left;
        
        [SettingIgnore]
        public float FontScale => ((int)FontSize) * 0.1f + 0.4f;
    }
    public ChatUIMenu ChatUI { get; set; } = new();
    
    [DefaultButtonBinding(button: Buttons.Back, key: Keys.T)]
    public ButtonBinding OpenChat { get; set; }
}