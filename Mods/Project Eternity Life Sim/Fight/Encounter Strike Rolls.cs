namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The rolls of one prepared Strike, played one stage at a time: the reaction of the target, the attack roll, the reroll of the target, then the damage roll.
    /// It stops while the target has a question to answer and goes on once the answer is written. The damage is left in the context, not applied.
    /// </summary>
    public sealed class EncounterStrikeRolls : EncounterSequence
    {
        public enum Stages { OfferDefenseReaction, RollAttack, OfferDefensiveRoll, RollDamage }

        public readonly StrikeContext Context;
        private readonly Skirmish Fight;
        private readonly EncounterDefenseReactionOffer DefenseReactionOffer;
        private Stages Stage;
        private DefensiveRollChoice DefensiveRoll;

        // Set when the flat check fails: the Strike ends there, without a damage roll.
        public bool FlatCheckFailed;

        public EncounterStrikeRolls(Skirmish Fight, StrikeContext Context)
        {
            this.Fight = Fight;
            this.Context = Context;
            DefenseReactionOffer = new EncounterDefenseReactionOffer(Fight, Context.Attacker, Context.Target);
            Stage = Stages.OfferDefenseReaction;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferDefenseReaction)
            {
                DefenseReactionOffer.PlayStages();
                if (DefenseReactionOffer.IsComplete)
                {
                    Context.DefenseReaction = DefenseReactionOffer.UsedReaction;
                    Stage = Stages.RollAttack;
                }
            }

            if (Stage == Stages.RollAttack)
            {
                if (Fight.Strikes.RollStrikeAttack(Context))
                {
                    Stage = Stages.OfferDefensiveRoll;
                }
                else
                {
                    FlatCheckFailed = true;
                    IsComplete = true;
                }
            }

            if (Stage == Stages.OfferDefensiveRoll)
            {
                OfferDefensiveRoll();
            }

            if (Stage == Stages.RollDamage)
            {
                Fight.Strikes.RollStrikeDamage(Context);
                IsComplete = true;
            }
        }

        // Lets the target reroll the attack once its degree is known. An image takes the blow before any reroll.
        private void OfferDefensiveRoll()
        {
            if (DefensiveRoll == null)
            {
                if (Context.Target.Combat.Images <= 0)
                {
                    DefensiveRoll = Fight.AskDefensiveRoll(Context.Attacker, Context.Target, DefensiveRollKinds.Attack, Context.Degree, Context.Natural, Context.UsesFortune);
                }

                if (DefensiveRoll == null)
                {
                    Stage = Stages.RollDamage;
                    return;
                }
            }

            if (DefensiveRoll.Completed)
            {
                Context.Natural = DefensiveRoll.SelectedNatural;
                Stage = Stages.RollDamage;
            }
        }
    }
}
