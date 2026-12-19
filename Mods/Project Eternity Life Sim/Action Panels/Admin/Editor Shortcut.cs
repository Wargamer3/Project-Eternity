using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One remappable command of the world editor: its key, with or without Ctrl, and the gamepad button that stands in for it.
    public sealed class EditorShortcut
    {
        public readonly EditorShortcuts.Actions Action;
        public readonly string Name;
        // Where the command applies, such as "Scene selection" or "All pages".
        public readonly string Context;
        public readonly Keys DefaultKey;
        public readonly bool DefaultControl;
        public readonly bool HasDefaultPadButton;
        public readonly Buttons DefaultPadButton;
        public Keys Key;
        public bool Control;
        public bool HasPadButton;
        public Buttons PadButton;

        public EditorShortcut(EditorShortcuts.Actions Action, string Name, string Context, Keys DefaultKey, bool DefaultControl, bool HasDefaultPadButton, Buttons DefaultPadButton)
        {
            this.Action = Action;
            this.Name = Name;
            this.Context = Context;
            this.DefaultKey = DefaultKey;
            this.DefaultControl = DefaultControl;
            this.HasDefaultPadButton = HasDefaultPadButton;
            this.DefaultPadButton = DefaultPadButton;
            Reset();
        }

        public void Reset()
        {
            Key = DefaultKey;
            Control = DefaultControl;
            HasPadButton = HasDefaultPadButton;
            PadButton = DefaultPadButton;
        }

        public bool IsDefault()
        {
            return Key == DefaultKey && Control == DefaultControl && HasPadButton == HasDefaultPadButton && (!HasPadButton || PadButton == DefaultPadButton);
        }
    }
}
