namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An affliction a creature has: its stage, the DC of the saves against it, the hours of the world left before its onset ends, before its next save and before it ends,
    // and whether its last save succeeded, which a virulent affliction needs twice in a row. The conditions of its stage carry it as their source and end with the stage.
    public sealed class ActiveAffliction
    {
        public readonly Affliction Asset;
        public readonly PlayerCharacter SourceCreature;
        public readonly int DifficultyClass;
        // The rank of the spell that gave the affliction, compared for incapacitation. 0 when its saves don't have incapacitation.
        public readonly int IncapacitationRank;
        public readonly bool IsMagical;
        public int Stage;
        public double OnsetHoursLeft;
        public double HoursUntilSave;
        public bool HasMaximumDuration;
        public double HoursLeft;
        public bool SucceededLastSave;

        public ActiveAffliction(Affliction Asset, PlayerCharacter SourceCreature, int DifficultyClass, int IncapacitationRank, bool IsMagical, int Stage)
        {
            this.Asset = Asset;
            this.SourceCreature = SourceCreature;
            this.DifficultyClass = DifficultyClass;
            this.IncapacitationRank = IncapacitationRank;
            this.IsMagical = IsMagical;
            this.Stage = Stage;
        }
    }
}
