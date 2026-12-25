namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action of a companion that is part of one of its master's. When both attack as one, the attack its master just made doesn't count for its penalty: it does
    // afterwards.
    public sealed class EncounterCompanionAction : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Companion;
        private readonly EncounterFollowUpAction Action;
        private readonly bool SharesAttackPenalty;
        private bool HoldsAttack;

        public EncounterCompanionAction(Skirmish Fight, CastableSpell CompanionAction, PlayerCharacter Target, bool SharesAttackPenalty)
        {
            this.Fight = Fight;
            this.SharesAttackPenalty = SharesAttackPenalty;
            Companion = CompanionAction.SpellUser;
            Action = new EncounterFollowUpAction(Fight, CompanionAction, Target);
        }

        public override void PlayStages()
        {
            if (SharesAttackPenalty && !HoldsAttack && Companion.Vitality.StrikesThisTurn > 0)
            {
                HoldsAttack = true;
                Companion.Vitality.StrikesThisTurn--;
            }

            Action.PlayStages();
            if (!Action.IsComplete)
            {
                return;
            }

            if (HoldsAttack)
            {
                Companion.Vitality.StrikesThisTurn++;
            }

            IsComplete = true;
        }
    }
}
