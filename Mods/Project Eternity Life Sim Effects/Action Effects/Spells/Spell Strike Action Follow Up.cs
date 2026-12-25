using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the Strikes that deliver a spell are over, its user goes on with another action on each creature they struck, or around it when it fell, at the rank of the spell.
    public sealed class SpellStrikeActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;
        // The degree of the Strike that calls for the action.
        private readonly string When;
        private readonly bool TakesSpellDamageType;
        private readonly bool TakesStrikeDamageType;

        public SpellStrikeActionFollowUp(string ActionPath, string When, bool TakesSpellDamageType, bool TakesStrikeDamageType)
        {
            this.ActionPath = ActionPath;
            this.When = When;
            this.TakesSpellDamageType = TakesSpellDamageType;
            this.TakesStrikeDamageType = TakesStrikeDamageType;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            Spell FollowUpAction = new Spell(ActionPath);
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (SpellStrikeResult MadeStrikeResult in SpellCastContext.StrikeDelivery.ListMadeResult)
            {
                if (FightRoll.ConditionMatches(When, MadeStrikeResult.Degree))
                {
                    CastableSpell FollowUpCast = new CastableSpell(SpellUser, FollowUpAction, GetChoice(SpellCastContext, MadeStrikeResult), null, SpellCastContext.CastRank, false);
                    ListSequence.Add(new EncounterFollowUpAction(Fight, FollowUpCast, MadeStrikeResult.StruckCreature, CastableSpell.HasArea(FollowUpAction.Area)));
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }

        private string GetChoice(LifeSimSpellCastContext SpellCastContext, SpellStrikeResult MadeStrikeResult)
        {
            if (TakesStrikeDamageType)
            {
                return MadeStrikeResult.Context.Roll.DamageType;
            }

            if (TakesSpellDamageType && SpellCastContext.ListDamage.Count > 0)
            {
                return SpellCastContext.ListDamage[0].Type;
            }

            return string.Empty;
        }
    }
}
