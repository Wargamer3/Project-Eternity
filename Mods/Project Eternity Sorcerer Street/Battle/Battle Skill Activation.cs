using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleSkillActivation
    {
        private readonly SorcererStreetBattleContext Context;

        public BattleSkillActivation(SorcererStreetBattleContext Context)
        {
            this.Context = Context;
        }

        public void ActivateSkill(SkillActivationContext CollectedSkills)
        {
            if (Context.SelfCreature == null)
            {
                return;
            }

            ActivateSkill(CollectedSkills.DicSkillActivation, CollectedSkills.CreatureEnchant, CollectedSkills.PlayerEnchant, CollectedSkills.SkillSourceItem, CollectedSkills.SkillSourceCreature, CollectedSkills.RequirementName);
        }

        public void ActivateSkill(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation)
        {
            ActivateSkill(DicSkillActivation, null, null, null, null, null);
        }

        private void ActivateSkill(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation, Enchant CreatureEnchant, Enchant PlayerEnchant, Card SkillSourceItem,
            CreatureCard SkillSourceCreature, string RequirementName)
        {
            bool InBattle = Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Context.InvaderCreature != null && Context.DefenderCreature != null;
            BattleAttackOrderChange AttackOrderChange = null;
            if (InBattle)
            {
                AttackOrderChange = new BattleAttackOrderChange(Context);
            }

            foreach (KeyValuePair<BaseAutomaticSkill, List<BaseSkillActivation>> SkillWithActivations in DicSkillActivation)
            {
                BaseAutomaticSkill AutomaticSkill = SkillWithActivations.Key;
                foreach (BaseSkillActivation CollectedActivation in SkillWithActivations.Value)
                {
                    if (SkillSourceItem != null && (Context.SelfCreature.Item != SkillSourceItem || !SkillSourceItem.ListActiveSkill.Contains(AutomaticSkill)))
                    {
                        break;
                    }

                    bool SkillUserAbility = SkillSourceItem != null;
                    if (CreatureEnchant != null && AutomaticSkill == CreatureEnchant.Skill)
                    {
                        if (CreatureEnchant != Context.SelfCreature.Creature.Enchant)
                        {
                            break;
                        }
                    }
                    else if (PlayerEnchant != null && AutomaticSkill == PlayerEnchant.Skill)
                    {
                        if (Context.SelfCreature.Owner == null || PlayerEnchant != Context.SelfCreature.Owner.Enchant)
                        {
                            break;
                        }
                    }
                    else if (SkillSourceCreature != null)
                    {
                        if (SkillSourceCreature != Context.SelfCreature.Creature)
                        {
                            break;
                        }

                        SkillUserAbility = true;
                    }

                    if (InBattle && SkillUserAbility && SorcererStreetBattleContext.IsBattleParalyzed(Context.SelfCreature))
                    {
                        break;
                    }

                    ActivateSkill(AutomaticSkill, CollectedActivation, CreatureEnchant, PlayerEnchant, SkillSourceItem, RequirementName);
                }
            }

            if (InBattle)
            {
                AttackOrderChange.QueueChangedOrderAnimations();
            }
        }

        private void ActivateSkill(BaseAutomaticSkill Skill, BaseSkillActivation Activation, Enchant CreatureEnchant, Enchant PlayerEnchant, Card SkillSourceItem, string ResultRequirement)
        {
            bool InBattle = Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && Context.InvaderCreature != null && Context.DefenderCreature != null;
            bool CreatureEnchantAtBattleEnd = ResultRequirement == ActionPanelBattleEndPhase.RequirementName && CreatureEnchant != null && Skill == CreatureEnchant.Skill;
            bool AfterBattleSkill = ResultRequirement == ActionPanelBattleEarlyResultPhase.RequirementName
                || ResultRequirement == ActionPanelBattleItemDefeatDamagePhase.RequirementName || ResultRequirement == ActionPanelBattleLateDefeatPhase.RequirementName
                || ResultRequirement == ActionPanelBattleDefeatRewardsPhase.RequirementName || ResultRequirement == ActionPanelBattleItemDefeatRewardsPhase.RequirementName
                || ResultRequirement == ActionPanelBattleEndPhase.RequirementName;

            if (AfterBattleSkill && !InBattle)
            {
                return;
            }

            if (InBattle && (Context.SelfCreature.DisplacedFromBattle || !Context.CanUseEffectsOrAbilities || (!CreatureEnchantAtBattleEnd
                && !Context.BattleSuppression.AllowsActivation(Activation, Context.EndBattleAbilitiesAllowed))))
            {
                return;
            }

            BaseSkillActivation PreviousSkillActivation = Context.ActiveSkillActivation;
            BaseAutomaticSkill PreviousAutomaticSkill = Context.ActiveSkillSource;
            Card PreviousSkillSourceItem = Context.ActiveSkillItem;
            Context.ActiveSkillActivation = Activation;
            Context.ActiveSkillSource = Skill;
            Context.ActiveSkillItem = SkillSourceItem;

            ExecuteActiveSkill(Skill, Activation, CreatureEnchant, PlayerEnchant, ResultRequirement, InBattle, AfterBattleSkill, CreatureEnchantAtBattleEnd);

            Context.ActiveSkillActivation = PreviousSkillActivation;
            Context.ActiveSkillSource = PreviousAutomaticSkill;
            Context.ActiveSkillItem = PreviousSkillSourceItem;
        }

        private void ExecuteActiveSkill(BaseAutomaticSkill Skill, BaseSkillActivation Activation, Enchant CreatureEnchant, Enchant PlayerEnchant, string ResultRequirement,
            bool InBattle, bool AfterBattleSkill, bool CreatureEnchantAtBattleEnd)
        {
            bool BattleEnd = ActivationHasRequirement(Activation, ActionPanelBattleEndPhase.RequirementName);

            if (AfterBattleSkill && !CanRunCollectedBattleSkill(ResultRequirement, CreatureEnchant, PlayerEnchant, CreatureEnchantAtBattleEnd))
            {
                return;
            }

            bool EarlyBattleResult = ResultRequirement == ActionPanelBattleEarlyResultPhase.RequirementName;
            if (InBattle && (BattleEnd || EarlyBattleResult || ResultRequirement == ActionPanelBattleItemDefeatDamagePhase.RequirementName
                || ResultRequirement == ActionPanelBattleLateDefeatPhase.RequirementName))
            {
                if (!Context.SelfCreature.StartBattleResultActivation(Activation))
                {
                    return;
                }
            }

            if (!Activation.RollActivationChance())
            {
                return;
            }

            BattleCreatureInfo AbilityOwner = Context.SelfCreature;
            BattleCreatureInfo AbilityOpponent = Context.OpponentCreature;
            SorcererStreetBattleContext.EffectActivationPhases AbilityPhase = Context.EffectActivationPhase;
            TerrainSorcererStreet AbilityTerritory = Context.ActiveTerrain;
            for (int E = 0; E < Activation.ListEffect.Count; ++E)
            {
                foreach (AutomaticSkillTargetType EffectTarget in Activation.ListEffectTargetReal[E])
                {
                    SetAbilityTarget(AbilityOwner, AbilityOpponent, AbilityPhase, AbilityTerritory);
                    if (AfterBattleSkill && !CanRunCollectedBattleSkill(ResultRequirement, CreatureEnchant, PlayerEnchant, CreatureEnchantAtBattleEnd))
                    {
                        return;
                    }

                    if (EffectTarget.CanExecuteEffectOnTarget(Activation.ListEffect[E]))
                    {
                        EffectTarget.ExecuteAndAddEffectToTarget(Activation.ListEffect[E], Skill.Name);
                    }
                }
            }

            SetAbilityTarget(AbilityOwner, AbilityOpponent, AbilityPhase, AbilityTerritory);
        }

        private void SetAbilityTarget(BattleCreatureInfo AbilityOwner, BattleCreatureInfo AbilityOpponent, SorcererStreetBattleContext.EffectActivationPhases AbilityPhase,
            TerrainSorcererStreet AbilityTerritory)
        {
            Context.SelfCreature = AbilityOwner;
            Context.OpponentCreature = AbilityOpponent;
            Context.EffectActivationPhase = AbilityPhase;
            Context.ActiveTerrain = AbilityTerritory;
        }

        public void ActivateCreatureEnchant(Enchant CreatureEnchant, string RequirementName, bool Force)
        {
            BaseAutomaticSkill EnchantSkill = CreatureEnchant.Skill;
            BaseAutomaticSkill PreviousSkill = Context.ActiveSkillSource;
            Context.ActiveSkillSource = EnchantSkill;
            foreach (BaseSkillActivation Activation in EnchantSkill.GetAvailableActivation(RequirementName))
            {
                if (Force)
                {
                    Activation.ForceActivate(EnchantSkill.Name);
                }
                else
                {
                    Activation.Activate(EnchantSkill.Name);
                }
            }

            Context.ActiveSkillSource = PreviousSkill;
        }

        public static bool ActivationHasRequirement(BaseSkillActivation Activation, string RequirementName)
        {
            for (int R = 0; R < Activation.ListRequirement.Count; R++)
            {
                if (Activation.ListRequirement[R].SkillRequirementName == RequirementName)
                {
                    return true;
                }
            }

            return false;
        }

        public List<SkillActivationContext> GetAvailableActivation(string RequirementName)
        {
            List<SkillActivationContext> ListSkillActivation = new List<SkillActivationContext>();

            bool InBattle = Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle;
            if (InBattle && (Context.SelfCreature.DisplacedFromBattle || !Context.CanUseEffectsOrAbilities))
            {
                return ListSkillActivation;
            }

            bool BattleAbilitiesAllowed = !InBattle || Context.BattleSuppression.AllowsRequirement(RequirementName, Context.EndBattleAbilitiesAllowed);
            CreatureCard SourceCreature = Context.SelfCreature.Creature;
            Enchant CreatureEnchant = SourceCreature.Enchant;
            bool CreatureEnchantAtBattleEnd = RequirementName == ActionPanelBattleEndPhase.RequirementName && CreatureEnchant != null;
            if (!BattleAbilitiesAllowed && !CreatureEnchantAtBattleEnd)
            {
                return ListSkillActivation;
            }

            Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation;
            if (BattleAbilitiesAllowed)
            {
                DicSkillActivation = SourceCreature.GetAvailableActivation(RequirementName);
            }
            else
            {
                DicSkillActivation = new Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>>();
            }

            if (CreatureEnchant != null && CreatureEnchant.Skill != null)
            {
                List<BaseSkillActivation> ListActivation = CreatureEnchant.Skill.GetAvailableActivation(RequirementName);
                if (ListActivation != null && ListActivation.Count > 0)
                {
                    DicSkillActivation.Add(CreatureEnchant.Skill, ListActivation);
                }
            }

            Enchant PlayerEnchant = null;
            if (Context.SelfCreature.Owner != null)
            {
                PlayerEnchant = Context.SelfCreature.Owner.Enchant;
            }

            if (BattleAbilitiesAllowed && PlayerEnchant != null && PlayerEnchant.Skill != null)
            {
                List<BaseSkillActivation> ListActivation = PlayerEnchant.Skill.GetAvailableActivation(RequirementName);
                if (ListActivation != null && ListActivation.Count > 0)
                {
                    DicSkillActivation.Add(PlayerEnchant.Skill, ListActivation);
                }
            }

            if (DicSkillActivation.Count > 0)
            {
                ListSkillActivation.Add(new SkillActivationContext(null, DicSkillActivation, SourceCreature, CreatureEnchant, PlayerEnchant, RequirementName));
            }

            if (BattleAbilitiesAllowed && Context.SelfCreature.Item != null)
            {
                Card EquippedItem = Context.SelfCreature.Item;
                Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicItemSkillActivation = EquippedItem.GetAvailableActivation(RequirementName);
                if (DicItemSkillActivation.Count > 0)
                {
                    ListSkillActivation.Add(new SkillActivationContext(EquippedItem, DicItemSkillActivation, null, null, null, RequirementName));
                }
            }

            return ListSkillActivation;
        }

        public List<SkillActivationContext> GetBoostActivation(string RequirementName)
        {
            List<SkillActivationContext> ListSkillActivation = new List<SkillActivationContext>();
            if (Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle && (Context.SelfCreature.DisplacedFromBattle || !Context.CanUseBattleEffects
                || !Context.BattleSuppression.AllowsRequirement(RequirementName, Context.EndBattleAbilitiesAllowed)))
            {
                return ListSkillActivation;
            }

            foreach (TerrainSorcererStreet BoostCreatureTerritory in Context.ListBoostCreatureTerritory)
            {
                if (!CanCreatureUseEffect(BoostCreatureTerritory.DefendingCreature))
                {
                    continue;
                }

                Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation = BoostCreatureTerritory.DefendingCreature.GetAvailableActivation(RequirementName);
                if (DicSkillActivation.Count > 0)
                {
                    ListSkillActivation.Add(new SkillActivationContext(null, DicSkillActivation, null, null, null, RequirementName));
                }
            }

            return ListSkillActivation;
        }

        public bool HasCurrentSkillActivation(BattleCreatureInfo SkillUser)
        {
            if (Context.ActiveSkillSource == null || Context.ActiveSkillActivation == null || !Context.ActiveSkillSource.CurrentSkillLevel.ListActivation.Contains(Context.ActiveSkillActivation))
            {
                return false;
            }

            if (Context.ActiveSkillItem != null)
            {
                return SkillUser.Item == Context.ActiveSkillItem && Context.ActiveSkillItem.ListActiveSkill.Contains(Context.ActiveSkillSource);
            }

            return SkillUser.Creature.ListActiveSkill.Contains(Context.ActiveSkillSource);
        }

        public bool CanCreatureUseEffect(CreatureCard ActiveCreature)
        {
            return !ActiveCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
        }

        private bool CanRunCollectedBattleSkill(string RequirementName, Enchant CreatureEnchant, Enchant PlayerEnchant, bool CreatureEnchantAtBattleEnd)
        {
            if (Context.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle || Context.SelfCreature.DisplacedFromBattle
                || (Context.SelfCreature != Context.InvaderCreature && Context.SelfCreature != Context.DefenderCreature) || !Context.CanUseEffectsOrAbilities || (!CreatureEnchantAtBattleEnd
                && !Context.CanUseBattleEffects))
            {
                return false;
            }

            if (CreatureEnchant != null && Context.ActiveSkillSource == CreatureEnchant.Skill)
            {
                if (Context.SelfCreature.Creature.Enchant != CreatureEnchant)
                {
                    return false;
                }
            }
            else if (PlayerEnchant != null && Context.ActiveSkillSource == PlayerEnchant.Skill)
            {
                if (Context.SelfCreature.Owner.Enchant != PlayerEnchant)
                {
                    return false;
                }
            }
            else if (!HasCurrentSkillActivation(Context.SelfCreature))
            {
                return false;
            }

            if (!Context.ActiveSkillSource.CurrentSkillLevel.ListActivation.Contains(Context.ActiveSkillActivation))
            {
                return false;
            }

            foreach (BaseSkillRequirement SkillRequirement in Context.ActiveSkillActivation.ListRequirement)
            {
                if (SkillRequirement.SkillRequirementName != RequirementName)
                {
                    continue;
                }

                if (RequirementName == ActionPanelBattleEarlyResultPhase.RequirementName)
                {
                    return (Context.SelfCreature.FinalHP > 0 || Context.CanUseEndBattleEffects) && SkillRequirement.CanActicateManually(RequirementName);
                }

                if (RequirementName == ActionPanelBattleEndPhase.RequirementName)
                {
                    return CreatureEnchantAtBattleEnd || (Context.CanUseEndBattleEffects && Context.SelfCreature.FinalHP > 0);
                }

                return CreatureEnchantAtBattleEnd || (Context.CanUseEndBattleEffects && Context.SelfCreature.FinalHP <= 0 && !Context.SelfCreature.DefeatReturnSucceeded);
            }

            return false;
        }
    }
}
