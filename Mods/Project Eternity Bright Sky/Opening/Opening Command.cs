namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A command of the opening's text files with its values: a line of opening.scr (CAMERA 0, 1, 60, 0.15) or of a scene's cfg, whose first
    /// value can be a name (GND "opdat/dungeon/i01h12.mds", 0, 0, 0, 0, 0, 0).
    /// </summary>
    public class OpeningCommand
    {
        public readonly string Name;
        public readonly string Text;
        private readonly float[] ArrayValue;

        public OpeningCommand(string Name, string Text, float[] ArrayValue)
        {
            this.Name = Name;
            this.Text = Text;
            this.ArrayValue = ArrayValue;
        }

        public int ValueCount
        {
            get
            {
                return ArrayValue.Length;
            }
        }

        /// <summary>
        /// The value at an index, or 0 when the line has fewer.
        /// </summary>
        public float GetValue(int Index)
        {
            if (Index < 0 || Index >= ArrayValue.Length)
            {
                return 0f;
            }

            return ArrayValue[Index];
        }

        public int GetInteger(int Index)
        {
            return (int)GetValue(Index);
        }
    }
}
