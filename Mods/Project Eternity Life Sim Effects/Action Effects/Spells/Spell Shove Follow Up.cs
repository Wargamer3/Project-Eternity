using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user Shoves a creature that stands in the zone of the spell, once the zone is there or its user Sustained it.
    public sealed class SpellShoveFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            SpellShoveManeuver Shove = new SpellShoveManeuver(LastingSpell.CastSpell.Name, SpellCastContext.AttackBonus);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body != SpellUser && LastingSpell.ListZone[0].Contains(Fight, Body) && EncounterAwareness.CanTarget(Fight, SpellUser, Body) && Shove.CanTarget(Fight, SpellUser, Body))
                {
                    ListTarget.Add(Body);
                }
            }

            if (ListTarget.Count == 0)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            return new SpellShoveChoice(Fight, new SpellTargetChoice(SpellUser, "Choose who to Shove.", LastingSpell.SourceCastableSpell, ListTarget, true), Shove);
        }
    }
}
