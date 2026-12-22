namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EncounterManeuver
    {
        public readonly bool NeedsTarget;
        public readonly bool CanTargetNonHostile;
        public readonly bool CanTargetSelf;
        public readonly bool ProvokesMovementReactions;
        // The maneuver targets a corpse, as a spell that raises a ghost from it.
        public readonly bool TargetsCorpse;

        protected EncounterManeuver(bool NeedsTarget)
            : this(NeedsTarget, false)
        {
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile)
            : this(NeedsTarget, CanTargetNonHostile, false)
        {
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile, bool ProvokesMovementReactions, bool CanTargetSelf = false)
        {
            this.NeedsTarget = NeedsTarget;
            this.CanTargetNonHostile = CanTargetNonHostile;
            this.CanTargetSelf = CanTargetSelf;
            this.ProvokesMovementReactions = ProvokesMovementReactions;
        }

        protected EncounterManeuver(bool NeedsTarget, bool CanTargetNonHostile, bool ProvokesMovementReactions, bool CanTargetSelf, bool TargetsCorpse)
            : this(NeedsTarget, CanTargetNonHostile, ProvokesMovementReactions, CanTargetSelf)
        {
            this.TargetsCorpse = TargetsCorpse;
        }

        public abstract bool CanUse(PlayerCharacter Character);
        public abstract bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target);
        public abstract void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural);
    }
}
