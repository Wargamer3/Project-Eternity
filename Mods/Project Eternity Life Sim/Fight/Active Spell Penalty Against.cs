namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A status penalty an active spell gives a creature it affects to the rolls it makes against some creatures only, as against all but the one that challenged it.
    public sealed class ActiveSpellPenaltyAgainst
    {
        // Pair: the user of the spell and the creature it affects. AllButPair: every creature but these two.
        public enum Opponents : byte { SpellUserAndAllies, AllButPair, Everyone }

        public readonly int Value;
        // The rolls, separated by commas: Attack, Damage, Skill or a skill.
        public readonly string Rolls;
        public readonly Opponents Opponent;
        // The user of the spell has the same penalty, as in a duel that binds both.
        public readonly bool BindsSpellUser;
        // The mark of the spell the creature needs to have the penalty, as one it got by failing its save. Empty for none.
        public readonly string BearerMark;
        // The mark of the spell that frees an opponent from the penalty of the creature the spell affects. Empty for none.
        public readonly string ExemptMark;

        public ActiveSpellPenaltyAgainst(int Value, string Rolls, Opponents Opponent, bool BindsSpellUser, string BearerMark, string ExemptMark)
        {
            this.Value = Value;
            this.Rolls = Rolls;
            this.Opponent = Opponent;
            this.BindsSpellUser = BindsSpellUser;
            this.BearerMark = BearerMark;
            this.ExemptMark = ExemptMark;
        }

        // True when the creature the spell affects has the penalty to the roll against the opponent.
        public bool Hinders(ActiveSpell PenaltySpell, PlayerCharacter Creature, PlayerCharacter Target, string Roll)
        {
            if (!BattleCondition.Listed(Rolls, Roll) || (BearerMark.Length > 0 && !PenaltySpell.HasMark(Creature, BearerMark)))
            {
                return false;
            }

            return IsAgainst(PenaltySpell, Creature, Target) && (ExemptMark.Length == 0 || !PenaltySpell.HasMark(Target, ExemptMark));
        }

        // True when its user has the penalty to the roll against the opponent.
        public bool HindersSpellUser(ActiveSpell PenaltySpell, PlayerCharacter Target, string Roll)
        {
            return BindsSpellUser && BattleCondition.Listed(Rolls, Roll) && IsAgainst(PenaltySpell, PenaltySpell.SpellUser, Target);
        }

        private bool IsAgainst(ActiveSpell PenaltySpell, PlayerCharacter Creature, PlayerCharacter Target)
        {
            switch (Opponent)
            {
                case Opponents.SpellUserAndAllies:
                    return Target == PenaltySpell.SpellUser || ActiveSpellMarkModifier.IsAllied(PenaltySpell.SpellUser, Target);

                case Opponents.AllButPair:
                    return Target != Creature && Target != PenaltySpell.SpellUser && !PenaltySpell.ListAffected.Contains(Target);

                default:
                    return Target != Creature;
            }
        }
    }
}
