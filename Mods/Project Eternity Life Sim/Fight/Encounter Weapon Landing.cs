namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon thrown at a point with no creature on it, until the end of its flight.
    public sealed class EncounterWeaponLanding : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly EncounterWeaponFlight Flight;
        private readonly bool HitsTarget;
        private readonly StrikeContact Contact;

        public EncounterWeaponLanding(OverworldEncounter Encounter, EncounterWeaponFlight Flight, bool HitsTarget, StrikeContact Contact)
        {
            this.Encounter = Encounter;
            this.Flight = Flight;
            this.HitsTarget = HitsTarget;
            this.Contact = Contact;
        }

        public override void PlayStages()
        {
            if (!Contact.IsReached())
            {
                return;
            }

            Encounter.LandThrownWeapon(Flight, HitsTarget);
            IsComplete = true;
        }
    }
}
