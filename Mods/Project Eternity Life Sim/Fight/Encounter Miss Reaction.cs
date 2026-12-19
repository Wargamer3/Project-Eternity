using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the defender's reaction does once the attack it was used against has missed.
    /// The attack stays the last result of the fight, followed by what the reaction did.
    /// </summary>
    public sealed class EncounterMissReaction : EncounterSequence
    {
        public enum Stages { StartReaction, PlayReaction }

        private readonly Skirmish Fight;
        private readonly TargetedAttackReaction Reaction;
        private readonly PlayerCharacter Defender;
        private readonly PlayerCharacter Attacker;
        private Stages Stage;
        private EncounterSequence MissSequence;
        private Nullable<StrikeDegree> AttackDegree;
        private int AttackDamage;
        private int AttackPenalty;

        public EncounterMissReaction(Skirmish Fight, TargetedAttackReaction Reaction, PlayerCharacter Defender, PlayerCharacter Attacker)
        {
            this.Fight = Fight;
            this.Reaction = Reaction;
            this.Defender = Defender;
            this.Attacker = Attacker;
            Stage = Stages.StartReaction;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartReaction)
            {
                AttackDegree = Fight.LastDegree;
                AttackDamage = Fight.LastDamage;
                AttackPenalty = Fight.LastPenalty;
                LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
                LifeSimTargetedAttackContext TargetedAttackContext = LifeSimCharacterParams.GlobalParams.TargetedAttackContext;
                TargetedAttackContext.MissSequence = null;
                foreach (BaseAutomaticSkill ActiveSkill in Reaction.ListActiveSkill)
                {
                    BattleContext.Self = Defender;
                    BattleContext.Opponent = Attacker;
                    BattleContext.Roll = null;
                    BattleContext.Fight = Fight;
                    TargetedAttackContext.UsedReaction = Reaction;
                    ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterTargetedAttackMissedRequirementName);
                }

                MissSequence = TargetedAttackContext.MissSequence;
                Stage = Stages.PlayReaction;
            }

            if (MissSequence == null)
            {
                IsComplete = true;
                return;
            }

            MissSequence.PlayStages();
            if (MissSequence.IsComplete)
            {
                Fight.LastDegree = AttackDegree;
                Fight.LastDamage = AttackDamage;
                Fight.LastPenalty = AttackPenalty;
                IsComplete = true;
            }
        }
    }
}
