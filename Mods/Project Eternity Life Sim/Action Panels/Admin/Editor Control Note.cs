namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A control of the world editor that cannot be remapped, such as Escape or the camera keys, listed with the shortcuts.
    public sealed class EditorControlNote
    {
        public readonly string Name;
        public readonly string Context;
        public readonly string KeyboardText;
        public readonly string PadText;

        public EditorControlNote(string Name, string Context, string KeyboardText, string PadText)
        {
            this.Name = Name;
            this.Context = Context;
            this.KeyboardText = KeyboardText;
            this.PadText = PadText;
        }
    }
}
