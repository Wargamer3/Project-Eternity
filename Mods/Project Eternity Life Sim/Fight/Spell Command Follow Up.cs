using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each minion of the spell user the spell reached takes the hand, as if its master had commanded it.
    public sealed class SpellCommandFollowUp : SpellFollowUp
    {
        private readonly int MinionActions;

        public SpellCommandFollowUp(int MinionActions)
        {
            this.MinionActions = MinionActions;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (Fight.CanCommandMinion(ReachedCreature))
                {
                    ListSequence.Add(new EncounterMinionCommand(Fight, ReachedCreature, MinionActions));
                    break;
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
