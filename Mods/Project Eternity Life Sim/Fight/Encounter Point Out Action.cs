namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Point Out whose cost is paid.
    public sealed class EncounterPointOutAction : EncounterWatchedAction
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter User;
        private readonly CharacterCapability Capability;
        private readonly PlayerCharacter Target;

        public EncounterPointOutAction(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability Capability, PlayerCharacter Target)
            : base(Encounter, User, Capability)
        {
            Fight = Encounter.Fight;
            this.User = User;
            this.Capability = Capability;
            this.Target = Target;
        }

        protected override void TakeEffect()
        {
            EncounterPointOut.InformAllies(Fight, User, Capability.Name, Target);
        }
    }
}
