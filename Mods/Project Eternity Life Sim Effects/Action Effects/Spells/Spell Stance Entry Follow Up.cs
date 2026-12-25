using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of an action enters one of its stances as a part of it, without another action.
    public sealed class SpellStanceEntryFollowUp : SpellFollowUp
    {
        private readonly string StancePath;

        public SpellStanceEntryFollowUp(string StancePath)
        {
            this.StancePath = StancePath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter StanceUser = SpellCastContext.LastingSpell.SpellUser;
            OverworldEncounter Encounter = StanceUser.Combat.CombatEncounter;
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (CharacterCapability StanceCapability in StanceUser.GetEncounterCapabilities())
            {
                if (StanceCapability.RelativePath == StancePath && !StanceUser.Combat.IsInStance(StancePath) && StanceUser.Combat.GetKnownStance(StanceCapability).CanMaintain(StanceUser))
                {
                    CreatureAction StanceAction = new CreatureAction(Fight, StanceUser, CreatureAction.Kinds.Other, CreatureAction.Scopes.Part, StanceCapability, null);
                    ListSequence.Add(new EncounterStanceEntry(Encounter, StanceUser, StanceCapability, StanceAction));
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
