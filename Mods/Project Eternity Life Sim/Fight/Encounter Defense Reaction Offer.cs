using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Asks the target of an attack about each of its reactions in turn, until it uses one or declines them all.
    /// </summary>
    public sealed class EncounterDefenseReactionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        private readonly List<BaseAutomaticSkill> ListDefenseReactionSkill;
        private int NextDefenseReactionIndex;
        private BaseAutomaticSkill OfferedDefenseReactionSkill;
        private EncounterDecision DefenseReactionDecision;

        // The reaction the target uses against the attack. Null when it uses none.
        public TargetedAttackReaction UsedReaction;

        public EncounterDefenseReactionOffer(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            ListDefenseReactionSkill = new List<BaseAutomaticSkill>();
            // A character does not react against its own attack.
            if (Attacker != Target)
            {
                ListDefenseReactionSkill.AddRange(Target.GetTraitSkills());
            }
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (DefenseReactionDecision == null)
                {
                    if (NextDefenseReactionIndex >= ListDefenseReactionSkill.Count)
                    {
                        IsComplete = true;
                    }
                    else
                    {
                        OfferedDefenseReactionSkill = ListDefenseReactionSkill[NextDefenseReactionIndex];
                        NextDefenseReactionIndex++;
                        if (Fight.HasReaction(Target, OfferedDefenseReactionSkill.Description) && CanUseOfferedReaction())
                        {
                            DefenseReactionDecision = Fight.AskCombatDecision(Target, Attacker.Name + " targets " + Target.Name + ".", "Use " + OfferedDefenseReactionSkill.Description, "Decline");
                        }
                    }
                }
                else if (!DefenseReactionDecision.Answered)
                {
                    return;
                }
                else
                {
                    bool Accepted = DefenseReactionDecision.Accepted;
                    DefenseReactionDecision = null;
                    // The answer can come later: the target must still have the reaction and be able to use it.
                    if (Accepted && Target.GetTraitSkills().Contains(OfferedDefenseReactionSkill) && CanUseOfferedReaction()
                        && Fight.SpendReaction(Target, OfferedDefenseReactionSkill.Description))
                    {
                        UsedReaction = new TargetedAttackReaction(OfferedDefenseReactionSkill.Description);
                        LifeSimCharacterParams.GlobalParams.TargetedAttackContext.UsedReaction = UsedReaction;
                        OfferedDefenseReactionSkill.AddSkillEffectsToTarget(LifeSimRequirement.BeforeTargetedByAttackRequirementName);
                        IsComplete = true;
                    }
                }
            }
        }

        private bool CanUseOfferedReaction()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = Target;
            BattleContext.Opponent = Attacker;
            BattleContext.Roll = null;
            BattleContext.Fight = Fight;

            return OfferedDefenseReactionSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.BeforeTargetedByAttackRequirementName);
        }
    }
}
