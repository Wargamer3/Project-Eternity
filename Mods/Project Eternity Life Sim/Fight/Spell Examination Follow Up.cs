using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures whose save against the illusion gave one of the results examine it at once.
    public sealed class SpellExaminationFollowUp : SpellFollowUp
    {
        private readonly string Results;

        public SpellExaminationFollowUp(string Results)
        {
            this.Results = Results;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell Illusion = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (Illusion.HasSaveResult(ReachedCreature, Results))
                {
                    IllusionExamination.Examine(Fight, ReachedCreature, Illusion, RandomHelper.Next(20) + 1);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
