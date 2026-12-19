namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One button of an event battle (EB_KEY): the battle frame it reaches the mark on, the buttons it asks for, how early it lights (mode,
    /// 0 never), the buttons pressed so far while it was live, and whether it was answered, went past the mark or is lit this frame.
    /// </summary>
    public class DungeonEventBattleKey
    {
        public readonly int Frame;
        public readonly int Buttons;
        public readonly int Mode;
        public int Pressed;
        public bool IsHit;
        public bool IsPassed;
        public bool IsHighlighted;

        public DungeonEventBattleKey(int Frame, int Buttons, int Mode)
        {
            this.Frame = Frame;
            this.Buttons = Buttons;
            this.Mode = Mode;
            Pressed = 0;
            IsHit = false;
            IsPassed = false;
            IsHighlighted = false;
        }
    }
}
