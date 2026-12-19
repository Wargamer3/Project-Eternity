namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>One prepared Strike played one stage at a time. It stops while the target has a question to answer and goes on once the answer is written.
    /// A Strike timed to its swing deals its damage once the swing reaches the target.</summary>
    public sealed class EncounterStrike : EncounterSequence
    {
        public enum Stages { RollStrike, WaitForContact, ApplyDamage }

        public readonly StrikeContext Context;
        private readonly Skirmish Fight;
        private readonly bool TargetReactsToHit;
        // The moment the swing reaches the target. Null for a Strike that deals its damage as soon as it is rolled.
        private readonly StrikeContact Contact;
        private readonly EncounterStrikeRolls StrikeRolls;
        private Stages Stage;
        private EncounterStrikeDamage StrikeDamage;

        // The damage the Strike dealt. 0 until the damage stage is played.
        public int DamageDealt;

        public EncounterStrike(Skirmish Fight, StrikeContext Context, bool TargetReactsToHit)
            : this(Fight, Context, TargetReactsToHit, null)
        {
        }

        public EncounterStrike(Skirmish Fight, StrikeContext Context, bool TargetReactsToHit, StrikeContact Contact)
        {
            this.Fight = Fight;
            this.Context = Context;
            this.TargetReactsToHit = TargetReactsToHit;
            this.Contact = Contact;
            StrikeRolls = new EncounterStrikeRolls(Fight, Context);
            Stage = Stages.RollStrike;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.RollStrike)
            {
                StrikeRolls.PlayStages();
                if (!StrikeRolls.IsComplete)
                {
                    return;
                }

                if (StrikeRolls.FlatCheckFailed)
                {
                    IsComplete = true;
                    return;
                }

                Stage = Stages.WaitForContact;
            }

            if (Stage == Stages.WaitForContact)
            {
                if (Contact != null && !Contact.IsReached())
                {
                    return;
                }

                StrikeDamage = new EncounterStrikeDamage(Fight, Context);
                Stage = Stages.ApplyDamage;
            }

            StrikeDamage.PlayStages();
            DamageDealt = StrikeDamage.DamageDealt;
            if (StrikeDamage.IsComplete)
            {
                if (TargetReactsToHit && Context.Roll.Hit)
                {
                    Context.Target.Animation.ReactToCombatHit();
                }

                IsComplete = true;
            }
        }
    }
}
