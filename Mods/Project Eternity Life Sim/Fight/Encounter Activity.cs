namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An activity in progress: a capability whose cost covers several basic actions used one after the other, such as Mixed Maneuver or Winding Flow.
    /// The first basic action pays the cost of the activity and the following ones are free.
    /// </summary>
    public sealed class EncounterActivity
    {
        public readonly PlayerCharacter Character;
        public readonly CharacterCapability Capability;
        public readonly int Round;
        public readonly bool DefersAttackPenalty;
        public readonly int StartingAttackCount;
        public int UsedActionCount;

        public EncounterActivity(PlayerCharacter Character, CharacterCapability Capability, int Round, bool DefersAttackPenalty, int StartingAttackCount)
        {
            this.Character = Character;
            this.Capability = Capability;
            this.Round = Round;
            this.DefersAttackPenalty = DefersAttackPenalty;
            this.StartingAttackCount = StartingAttackCount;
        }
    }
}
