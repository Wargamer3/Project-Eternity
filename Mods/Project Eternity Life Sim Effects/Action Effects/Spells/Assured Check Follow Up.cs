using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The next check of the user of an action with a skill isn't rolled (AssuredChecks), once the action is done.
    public sealed class AssuredCheckFollowUp : SpellFollowUp
    {
        private readonly string SkillPath;

        public AssuredCheckFollowUp(string SkillPath)
        {
            this.SkillPath = SkillPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            AssuredCheckEffect.ChooseSkill(SpellCastContext.LastingSpell.SpellUser, SkillPath);
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
