using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures a spell reaches put a condition aside until some of their turns end.
    public sealed class SpellSuspendedConditionFollowUp : SpellFollowUp
    {
        private readonly string ConditionName;
        private readonly int TurnEnds;

        public SpellSuspendedConditionFollowUp(string ConditionName, int TurnEnds)
        {
            this.ConditionName = ConditionName;
            this.TurnEnds = TurnEnds;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                ReachedCreature.Combat.PutConditionAside(ConditionName, TurnEnds);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
