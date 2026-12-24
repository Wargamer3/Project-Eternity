using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Once a Strike hit, its attacker is asked about a reaction the weapon gives it against the creature it struck (Strike Hit Reaction), as one that hauls the creature
    /// away. The reaction is a skill of one of the weapon's traits.
    /// </summary>
    public sealed class EncounterStrikeHitReactionOffer : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter StruckCreature;
        private readonly StrikeRoll Roll;
        private readonly BaseAutomaticSkill ReactionSkill;
        private EncounterDecision ReactionDecision;

        public EncounterStrikeHitReactionOffer(Skirmish Fight, PlayerCharacter StruckCreature, StrikeRoll Roll, BaseAutomaticSkill ReactionSkill)
        {
            this.Fight = Fight;
            this.StruckCreature = StruckCreature;
            this.Roll = Roll;
            this.ReactionSkill = ReactionSkill;
        }

        // One offer for each reaction the traits of the weapon give, those it has for this Strike only included.
        public static void AddWeaponOffers(Skirmish Fight, PlayerCharacter StruckCreature, StrikeRoll Roll, List<EncounterSequence> ListFollowUpSequence)
        {
            List<Trait> ListWeaponTrait = new List<Trait>(Roll.ListAddedTrait);
            if (Roll.Weapon.ListTraits != null)
            {
                ListWeaponTrait.AddRange(Roll.Weapon.ListTraits);
            }

            foreach (Trait WeaponTrait in ListWeaponTrait)
            {
                foreach (BaseAutomaticSkill WeaponSkill in WeaponTrait.ListActiveSkill)
                {
                    if (LifeSimRequirement.HasRequirement(WeaponSkill, LifeSimRequirement.StrikeHitReactionRequirementName))
                    {
                        ListFollowUpSequence.Add(new EncounterStrikeHitReactionOffer(Fight, StruckCreature, Roll, WeaponSkill));
                    }
                }
            }
        }

        public override void PlayStages()
        {
            if (ReactionDecision == null)
            {
                if (!Fight.HasReaction(Roll.Who, ReactionSkill.Description) || !CanReact())
                {
                    IsComplete = true;
                    return;
                }

                string HitText = "hit ";
                if (Roll.Critical)
                {
                    HitText = "critically hit ";
                }

                ReactionDecision = Fight.AskCombatDecision(Roll.Who, Roll.Who.Name + " " + HitText + StruckCreature.Name + " with the " + Roll.Weapon.Name + ".", "Use " + ReactionSkill.Description,
                    "Decline");
            }

            if (!ReactionDecision.Answered)
            {
                return;
            }

            IsComplete = true;
            // The answer can come later: the reaction must still be possible.
            if (ReactionDecision.Accepted && CanReact() && Fight.SpendReaction(Roll.Who, ReactionSkill.Description))
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Roll.Who).AddText(" used ").AddAction(ReactionSkill.Description).AddText(" on ").AddCombatant(StruckCreature).AddText("."));
                ReactionSkill.AddSkillEffectsToTarget(LifeSimRequirement.StrikeHitReactionRequirementName);
            }
        }

        private bool CanReact()
        {
            if (StruckCreature.CurrentHP <= 0)
            {
                return false;
            }

            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            BattleContext.Self = Roll.Who;
            BattleContext.Opponent = StruckCreature;
            BattleContext.Roll = Roll;
            BattleContext.Fight = Fight;
            BattleContext.ThreatenedCreature = StruckCreature;
            return ReactionSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.StrikeHitReactionRequirementName);
        }
    }
}
