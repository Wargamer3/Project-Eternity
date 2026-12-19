namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>Plays the two contacts of a Strike pair one after the other, for a pair that has no animation to time them.</summary>
    public sealed class EncounterStrikePairContacts : EncounterSequence
    {
        public enum Stages { StartFirstContact, WaitForFirstContact, WaitForSecondContact }

        private readonly EncounterStrikePair Strikes;
        private readonly PlayerCharacter FirstTarget;
        private readonly PlayerCharacter SecondTarget;
        private Stages Stage;

        public EncounterStrikePairContacts(EncounterStrikePair Strikes, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget)
        {
            this.Strikes = Strikes;
            this.FirstTarget = FirstTarget;
            this.SecondTarget = SecondTarget;
            Stage = Stages.StartFirstContact;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartFirstContact)
            {
                Strikes.StartFirstContact();
                Stage = Stages.WaitForFirstContact;
            }
            else
            {
                Strikes.PlayStages();
            }

            if (Stage == Stages.WaitForFirstContact)
            {
                if (!Strikes.FirstContactPlayed)
                {
                    return;
                }

                if (Strikes.FirstHit)
                {
                    FirstTarget.Animation.ReactToCombatHit();
                }

                Strikes.StartSecondContact();
                Stage = Stages.WaitForSecondContact;
            }

            if (Strikes.IsComplete)
            {
                if (Strikes.SecondHit)
                {
                    SecondTarget.Animation.ReactToCombatHit();
                }

                IsComplete = true;
            }
        }
    }
}
