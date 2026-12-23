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
        // A spell lowered its stage, which one can do only once.
        public bool HadStageLowered;
        // The hours of the world it is held back for: its stage gives nothing and doesn't advance. Neither is saved: a loaded affliction is back.
        public double SuspendedHoursLeft;
        // The spell that draws it to another creature: held back while that spell lasts. Null for none.
        public ActiveSpell DrawingSpell;
        // The spell it ends with, and whether its stage can't change meanwhile, as one drawn from another creature. Null for one that lasts on its own.
        public ActiveSpell TiedSpell;
        public bool KeepsStage;

        public ActiveAffliction(Affliction Asset, PlayerCharacter SourceCreature, int DifficultyClass, int IncapacitationRank, bool IsMagical, int Stage)
        {
            this.Asset = Asset;
            this.SourceCreature = SourceCreature;
            this.DifficultyClass = DifficultyClass;
            this.IncapacitationRank = IncapacitationRank;
            this.IsMagical = IsMagical;
            this.Stage = Stage;
        }

        public bool IsSuspended()
        {
            return SuspendedHoursLeft > 0d || DrawingSpell != null;
        }
    }
}
