using Microsoft.Xna.Framework.Input;

namespace Celeste.Mod.SJArchipelago;

public class SJArchipelagoModuleSettings : EverestModuleSettings
{
    [SettingSubMenu]
    public class ChatUIMenu
    {
        [SettingRange(min: 2, max: 20)] 
        public int FadeTime { get; set; } = 5;
        
        public enum ChatWidthEnum
        {
            Tiny = 480,
            Small = 640,
            Medium = 960,
            Large = 1280,
            Full = 1920
        }
        
        [SettingRange(min: 1, max: 6)] 
        public ChatWidthEnum ChatWidth { get; set; } = ChatWidthEnum.Medium;

        public enum FontSizeEnum
        {
            Tiny,
            Small,
            Medium,
            Large,
        }
        public FontSizeEnum FontSize { get; set; } = FontSizeEnum.Medium;

        [SettingIgnore]
        public float FontScale => ((int)FontSize) * 0.1f + 0.4f;
    }
    public ChatUIMenu ChatUI { get; set; } = new();
    
    [DefaultButtonBinding(button: Buttons.Back, key: Keys.T)]
    public ButtonBinding OpenChat { get; set; }
}