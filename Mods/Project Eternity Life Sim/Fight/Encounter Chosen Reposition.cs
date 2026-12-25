namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature a hit lets its attacker Reposition without a check: the attacker chooses where it goes, within the distance and within its reach.
    /// </summary>
    public sealed class EncounterChosenReposition : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Chooser;
        private readonly PlayerCharacter MovedCreature;
        private readonly int DistanceFeet;
        private readonly bool GoesThroughChooser;
        private bool IsOffered;

        public EncounterChosenReposition(OverworldEncounter Encounter, PlayerCharacter Chooser, PlayerCharacter MovedCreature, int DistanceFeet, bool GoesThroughChooser)
        {
            this.Encounter = Encounter;
            this.Chooser = Chooser;
            this.MovedCreature = MovedCreature;
            this.DistanceFeet = DistanceFeet;
            this.GoesThroughChooser = GoesThroughChooser;
        }

        public override void PlayStages()
        {
            if (Encounter.HasPendingDisplacement())
            {
                return;
            }

            if (!IsOffered)
            {
                IsOffered = true;
                if (Chooser.CurrentHP <= 0 || MovedCreature.CurrentHP <= 0 || MovedCreature.Combat.CombatEncounter != Encounter)
                {
                    IsComplete = true;
                    return;
                }

                float ReachUnits = OverworldEncounter.GetReachUnits(Chooser, MovedCreature, MeleeReach.GetFeet(Chooser));
                Encounter.OfferCombatDisplacement(Chooser, MovedCreature, PracticeMath.ToUnits(DistanceFeet), ReachUnits, GoesThroughChooser);
            }

            IsComplete = !Encounter.HasPendingDisplacement() && !Encounter.IsBeingMoved(MovedCreature);
        }
    }
}
