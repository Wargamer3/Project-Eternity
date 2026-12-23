namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A scoop Donny would like to have (scoop_table): the flag of the story from which his memo tells of it, and what it says.
    /// </summary>
    public class ScoopNote
    {
        public readonly int Number;
        public readonly int Flag;
        public string Text;

        public ScoopNote(int Number, int Flag)
        {
            this.Number = Number;
            this.Flag = Flag;
            Text = string.Empty;
        }
    }
}
