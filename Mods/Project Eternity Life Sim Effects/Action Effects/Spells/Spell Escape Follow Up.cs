using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The held creatures a spell reaches can use a reaction to Escape, each of them or the one its user chooses.
    public sealed class SpellEscapeFollowUp : SpellFollowUp
    {
        private readonly bool IsForOne;
        private readonly string SpellUserSkillNames;
        private readonly string CooldownKey;
        private readonly bool IsFreeAction;

        public SpellEscapeFollowUp(bool IsForOne, string SpellUserSkillNames, string CooldownKey, bool IsFreeAction)
        {
            this.IsForOne = IsForOne;
            this.SpellUserSkillNames = SpellUserSkillNames;
            this.CooldownKey = CooldownKey;
            this.IsFreeAction = IsFreeAction;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            List<PlayerCharacter> ListHeldCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (EscapeRules.GetObstacles(Fight, ReachedCreature).Count > 0)
                {
                    ListHeldCreature.Add(ReachedCreature);
                }
            }

            if (IsForOne && ListHeldCreature.Count > 1)
            {
                SpellTargetChoice Choice = new SpellTargetChoice(SpellUser, "Choose who can Escape.", SpellCastContext.LastingSpell.SourceCastableSpell, ListHeldCreature, false);
                return new SpellEscapeChoice(Fight, Choice, SpellUserSkillNames, CooldownKey, IsFreeAction);
            }

            List<EncounterSequence> ListEscape = new List<EncounterSequence>();
            foreach (PlayerCharacter HeldCreature in ListHeldCreature)
            {
                ListEscape.Add(new GrantedEscape(SpellUser.Combat.CombatEncounter, HeldCreature, SpellUser, SpellUserSkillNames, CooldownKey, IsFreeAction));
            }

            return new EncounterOrderedSequences(ListEscape);
        }
    }
}
