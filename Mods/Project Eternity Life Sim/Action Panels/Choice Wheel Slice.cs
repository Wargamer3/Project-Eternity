namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a slice of a wheel shows (ChoiceWheel).
    public sealed class ChoiceWheelSlice
    {
        // Empty for a slice that holds nothing.
        public readonly string Name;
        // A few words under the name, such as the button that does the same. Empty for none.
        public readonly string Note;
        // How many actions it costs, shown as as many marks.
        public readonly int ActionCount;
        // A choice that can't be used now keeps its place, grayed out.
        public readonly bool IsUsable;
        // How much of its wait is left, from 0 for a choice that is ready to 1.
        public readonly float WaitShare;

        public ChoiceWheelSlice()
            : this(string.Empty, string.Empty, 0, false, 0f)
        {
        }

        public ChoiceWheelSlice(string Name, string Note, int ActionCount, bool IsUsable, float WaitShare)
        {
            this.Name = Name;
            this.Note = Note;
            this.ActionCount = ActionCount;
            this.IsUsable = IsUsable;
            this.WaitShare = WaitShare;
        }

        public bool IsEmpty()
        {
            return Name.Length == 0;
        }
    }
}
