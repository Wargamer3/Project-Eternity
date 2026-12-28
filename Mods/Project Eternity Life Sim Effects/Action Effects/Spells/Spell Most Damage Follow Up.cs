using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell hurt its creatures, its user uses an action with the most damage one of them took, which the spell stores for it.
    public sealed class SpellMostDamageFollowUp : SpellFollowUp
    {
        public enum Recipients { SpellUser, SpellTarget, ChosenCreature }

        private readonly string ActionPath;
        private readonly Recipients Recipient;
        private readonly int Multiplier;
        private readonly int Divisor;

        public SpellMostDamageFollowUp(string ActionPath, Recipients Recipient, int Multiplier, int Divisor)
        {
            this.ActionPath = ActionPath;
            this.Recipient = Recipient;
            this.Multiplier = Multiplier;
            this.Divisor = Divisor;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.StoredDamage = LastingSpell.MostDamageDealt * Multiplier / Divisor;
            if (LastingSpell.StoredDamage <= 0)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            CastableSpell GivenAction = new CastableSpell(LastingSpell.SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
            GivenAction.FollowedSpell = LastingSpell;
            switch (Recipient)
            {
                case Recipients.SpellTarget:
                    return new EncounterFollowUpAction(Fight, GivenAction, SpellCastContext.Target);

                case Recipients.ChosenCreature:
                    return new SpellChosenAction(Fight, GivenAction, false, true, -1);

                default:
                    return new EncounterFollowUpAction(Fight, GivenAction, LastingSpell.SpellUser);
            }
        }
    }
}
