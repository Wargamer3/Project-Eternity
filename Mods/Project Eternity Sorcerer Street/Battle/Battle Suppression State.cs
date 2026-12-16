using System;
using System.Collections.Generic;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleSuppressionState
    {
        public bool BattleEffectsAllowed { get; }
        public BattleCreatureInfo Invader { get; }
        public BattleCreatureInfo Defender { get; }

        public BattleSuppressionState(bool BattleEffectsAllowed)
        {
            this.BattleEffectsAllowed = BattleEffectsAllowed;
        }

        private BattleSuppressionState(bool BattleEffectsAllowed, BattleCreatureInfo Invader, BattleCreatureInfo Defender)
            : this(BattleEffectsAllowed)
        {
            this.Invader = Invader;
            this.Defender = Defender;
        }

        public static BattleSuppressionState Capture(BattleCreatureInfo Invader, BattleCreatureInfo Defender)
        {
            // Invading entry suppression remains active even if that creature is paralyzed.
            bool BattleEffectsAllowed = true;
            if (Invader != null && Invader.Creature != null && Invader.Creature.GetCurrentAbilities(EffectActivationPhases.None).EffectLimit)
            {
                BattleEffectsAllowed = false;
            }
            if (Defender != null && Defender.Creature != null)
            {
                CreatureCard Creature = Defender.Creature;
                if (Creature.GetCurrentAbilities(EffectActivationPhases.Enchant).EffectLimit || (Creature.GetCurrentAbilities(EffectActivationPhases.None).EffectLimit
                    && !Creature.IsParalyzed(EffectActivationPhases.Enchant) && !Creature.IsParalyzed(EffectActivationPhases.Battle)))
                {
                    BattleEffectsAllowed = false;
                }
            }
            return new BattleSuppressionState(BattleEffectsAllowed, Invader, Defender);
        }

        public bool AllowsRequirement(string Requirement, bool EndBattleEffectsAllowed)
        {
            if (!BattleEffectsAllowed)
            {
                return false;
            }
            return EndBattleEffectsAllowed || Requirement != ActionPanelBattleEndPhase.RequirementName
                && Requirement != ActionPanelBattleDefeatRewardsPhase.RequirementName && Requirement != ActionPanelBattleItemDefeatRewardsPhase.RequirementName
                && Requirement != ActionPanelBattleItemDefeatDamagePhase.RequirementName && Requirement != ActionPanelBattleLateDefeatPhase.RequirementName
                && Requirement != ActionPanelBattleAfterRecoveryPhase.RequirementName && Requirement != ActionPanelBattleAfterBattleRewardsPhase.RequirementName
                && Requirement != ActionPanelBattleAfterOpponentRegenerationPhase.RequirementName;
        }

        public bool AllowsActivation(BaseSkillActivation Activation, bool EndBattleEffectsAllowed)
        {
            if (!BattleEffectsAllowed)
            {
                return false;
            }
            foreach (BaseSkillRequirement Requirement in Activation.ListRequirement)
            {
                if (!AllowsRequirement(Requirement.SkillRequirementName, EndBattleEffectsAllowed))
                {
                    return false;
                }
            }
            return true;
        }

        public void SuppressMaterializedAbilities(CardAbilities Abilities, bool EndBattleEffectsAllowed)
        {
            if (!EndBattleEffectsAllowed)
            {
                Abilities.Regenerate = false;
            }
            if (BattleEffectsAllowed)
            {
                return;
            }
            Abilities.Regenerate = false;
            Abilities.AttackFirst = false;
            Abilities.AttackLast = false;
            Abilities.AttackTwice = false;
            Abilities.CriticalHit = false;
            Abilities.DamageMultiplier = 1f;
            Abilities.DamageModifier = -1;
            Abilities.ItemProtection = Abilities.Recycle = false;
            Abilities.ScrollAttack = Abilities.ScrollCriticalHit = false;
            Abilities.ArrayPenetrateAffinity = null;
            Abilities.ScrollValue = 0;
            Abilities.AttackDamageDisabled = false;
            Abilities.ListNeutralizeType.Clear();
            Abilities.ListReflectType.Clear();
        }
    }
}
