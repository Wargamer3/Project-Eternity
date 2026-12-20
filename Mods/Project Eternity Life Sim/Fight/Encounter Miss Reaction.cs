using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the reactions to an attack do once it has missed: what each reaction used against it then does, then the reactions the creatures of the fight
    /// use now, such as a spell that lets the target Step away. The attack stays the last result of the fight, followed by what the reactions did.
    /// </summary>
    public sealed class EncounterMissReaction : EncounterSequence
    {
        public enum Stages { StartReactions, PlayUsedReactions, OfferReactions, PlayOfferedReactions }

        private readonly Skirmish Fight;
        // The reactions used against the attack before it missed.
        private readonly AttackReactions Reactions;
        private readonly PlayerCharacter Defender;
        private readonly PlayerCharacter Attacker;
        // The attack is a Strike rather than a spell attack, and a ranged attack rather than a melee one.
        private readonly bool IsStrike;
        private readonly bool IsRanged;
        private readonly StrikeRoll Roll;
        private readonly string AttackName;
        private readonly StrikeDegree Degree;
        private readonly List<EncounterSequence> ListReactionSequence;
        private Stages Stage;
        private int NextReactionSequenceIndex;
        private EncounterAttackReactionOffer MissReactionOffer;
        private Nullable<StrikeDegree> AttackDegree;
        private int AttackDamage;
        private int AttackPenalty;

        public EncounterMissReaction(Skirmish Fight, AttackReactions Reactions, PlayerCharacter Defender, PlayerCharacter Attacker, bool IsStrike, bool IsRanged, StrikeRoll Roll,
            string AttackName, StrikeDegree Degree)
        {
            this.Degree = Degree;
            this.Fight = Fight;
            this.Reactions = Reactions;
            this.Defender = Defender;
            this.Attacker = Attacker;
            this.IsStrike = IsStrike;
            this.IsRanged = IsRanged;
            this.Roll = Roll;
            this.AttackName = AttackName;
            ListReactionSequence = new List<EncounterSequence>();
            Stage = Stages.StartReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartReactions)
            {
                AttackDegree = Fight.LastDegree;
                AttackDamage = Fight.LastDamage;
                AttackPenalty = Fight.LastPenalty;
                ActivateUsedReactions();
                Stage = Stages.PlayUsedReactions;
            }

            if (Stage == Stages.PlayUsedReactions)
            {
                if (!PlayReactionSequences())
                {
                    return;
                }

                MissReactionOffer = new EncounterAttackReactionOffer(Fight, Attacker, Defender, IsStrike, IsRanged, Roll, AttackName, Degree,
                    LifeSimRequirement.AfterTargetedAttackMissedRequirementName, Reactions);
                Stage = Stages.OfferReactions;
            }

            if (Stage == Stages.OfferReactions)
            {
                MissReactionOffer.PlayStages();
                if (!MissReactionOffer.IsComplete)
                {
                    return;
                }

                ListReactionSequence.AddRange(MissReactionOffer.ListReactionSequence);
                Stage = Stages.PlayOfferedReactions;
            }

            if (!PlayReactionSequences())
            {
                return;
            }

            Fight.LastDegree = AttackDegree;
            Fight.LastDamage = AttackDamage;
            Fight.LastPenalty = AttackPenalty;
            IsComplete = true;
        }

        // Activates what each reaction used against the attack adds once it missed, for its own reactor, and keeps what they then do.
        private void ActivateUsedReactions()
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            LifeSimTargetedAttackContext TargetedAttackContext = LifeSimCharacterParams.GlobalParams.TargetedAttackContext;
            foreach (TargetedAttackReaction UsedReaction in Reactions.ListUsedReaction)
            {
                TargetedAttackContext.ReactionSequence = null;
                foreach (BaseAutomaticSkill ActiveSkill in UsedReaction.ListActiveSkill)
                {
                    BattleContext.Self = UsedReaction.Reactor;
                    BattleContext.Opponent = Attacker;
                    BattleContext.Roll = Roll;
                    BattleContext.Fight = Fight;
                    BattleContext.ThreatenedCreature = Defender;
                    TargetedAttackContext.IsStrike = IsStrike;
                    TargetedAttackContext.IsRanged = IsRanged;
                    TargetedAttackContext.Degree = Degree;
                    TargetedAttackContext.UsedReaction = UsedReaction;
                    ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterTargetedAttackMissedRequirementName);
                }

                if (TargetedAttackContext.ReactionSequence != null)
                {
                    ListReactionSequence.Add(TargetedAttackContext.ReactionSequence);
                }
            }
        }

        // Plays what the reactions do, one after the other. False while one of them waits.
        private bool PlayReactionSequences()
        {
            while (NextReactionSequenceIndex < ListReactionSequence.Count)
            {
                EncounterSequence ReactionSequence = ListReactionSequence[NextReactionSequenceIndex];
                ReactionSequence.PlayStages();
                if (!ReactionSequence.IsComplete)
                {
                    return false;
                }

                NextReactionSequenceIndex++;
            }

            return true;
        }
    }
}
