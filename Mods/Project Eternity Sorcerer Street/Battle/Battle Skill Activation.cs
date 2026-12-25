using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleSkillActivation
    {
        public enum AbilitySources { Creature, CreatureEnchant, PlayerEnchant, Item, World, Weather }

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

            ActivateSkill(CollectedSkills.DicSkillActivation, CollectedSkills.SkillSourceItem, CollectedSkills.IsSkillUserAbility, CollectedSkills.RequirementName);
        }

        public void ActivateSkill(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation)
        {
            ActivateSkill(DicSkillActivation, null, false, null);
        }

        private void ActivateSkill(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation, Card SkillSourceItem, bool IsSkillUserAbility, string RequirementName)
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
                    if (InBattle && IsSkillUserAbility && SorcererStreetBattleContext.IsBattleParalyzed(Context.SelfCreature))
                    {
                        break;
                    }

                    ActivateSkill(AutomaticSkill, CollectedActivation, SkillSourceItem, RequirementName, InBattle);
                }
            }

            if (InBattle)
            {
                AttackOrderChange.QueueChangedOrderAnimations();
            }
        }

        private void ActivateSkill(BaseAutomaticSkill Skill, BaseSkillActivation Activation, Card SkillSourceItem, string RequirementName, bool InBattle)
        {
            if (InBattle && (Context.SelfCreature.DisplacedFromBattle || !Context.CanUseEffectsOrAbilities))
            {
                return;
            }

            BaseSkillActivation PreviousSkillActivation = Context.ActiveSkillActivation;
            BaseAutomaticSkill PreviousAutomaticSkill = Context.ActiveSkillSource;
            Card PreviousSkillSourceItem = Context.ActiveSkillItem;
            Context.ActiveSkillActivation = Activation;
            Context.ActiveSkillSource = Skill;
            Context.ActiveSkillItem = SkillSourceItem;

            ExecuteActiveSkill(Skill, Activation, RequirementName, InBattle);

            Context.ActiveSkillActivation = PreviousSkillActivation;
            Context.ActiveSkillSource = PreviousAutomaticSkill;
            Context.ActiveSkillItem = PreviousSkillSourceItem;
        }

        private void ExecuteActiveSkill(BaseAutomaticSkill Skill, BaseSkillActivation Activation, string RequirementName, bool InBattle)
        {
            if (InBattle && (ActivationHasRequirement(Activation, ActionPanelBattleEndPhase.RequirementName) || RequirementName == ActionPanelBattleEarlyResultPhase.RequirementName
                || RequirementName == ActionPanelBattleItemDefeatDamagePhase.RequirementName || RequirementName == ActionPanelBattleLateDefeatPhase.RequirementName))
            {
                if (!Context.SelfCreature.StartBattleResultActivation(Activation))
                {
                    return;
                }
            }

            BattleCreatureInfo AbilityOwner = Context.SelfCreature;
            BattleCreatureInfo AbilityOpponent = Context.OpponentCreature;
            SorcererStreetBattleContext.EffectActivationPhases AbilityPhase = Context.EffectActivationPhase;
            TerrainSorcererStreet AbilityTerritory = Context.ActiveTerrain;
            if (InBattle && IsReflectedScrollEffect(Activation))
            {
                Context.SetCreatures(AbilityOpponent, AbilityOwner);
            }

            Activation.Activate(Skill.Name);
            SetAbilityTarget(AbilityOwner, AbilityOpponent, AbilityPhase, AbilityTerritory);
        }

        private bool IsReflectedScrollEffect(BaseSkillActivation Activation)
        {
            if (!ActivationHasRequirement(Activation, ActionPanelBattleAttackDamagePhase.ScrollHitRequirementName))
            {
                return false;
            }

            CardAbilities ScrollUserAbilities = Context.SelfCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            return Context.OpponentCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ReflectsAttack(ScrollUserAbilities);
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

        public List<SkillActivationContext> GetAvailableActivation(string RequirementName, AbilitySources Source)
        {
            List<SkillActivationContext> ListSkillActivation = new List<SkillActivationContext>();

            bool InBattle = Context.EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle;
            if (InBattle && (Context.SelfCreature.DisplacedFromBattle || !Context.CanUseEffectsOrAbilities))
            {
                return ListSkillActivation;
            }

            if (InBattle && RequirementName == ActionPanelBattleAttackBonusPhase.RequirementName
                && Context.SelfCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).AttackBonusLimit)
            {
                return ListSkillActivation;
            }

            bool BattleAbilitiesAllowed = !InBattle || Context.BattleSuppression.AllowsRequirement(RequirementName, Context.EndBattleAbilitiesAllowed);
            switch (Source)
            {
                case AbilitySources.Creature:
                    if (BattleAbilitiesAllowed)
                    {
                        AddSourceActivation(ListSkillActivation, Context.SelfCreature.Creature.GetAvailableActivation(RequirementName), null, true, RequirementName);
                        if (Context.SelfCreature.Creature.GetCurrentAbilities(Context.EffectActivationPhase).UsesSupportAbilities)
                        {
                            AddSupportCreatureActivation(ListSkillActivation, RequirementName);
                        }
                    }
                    break;

                case AbilitySources.CreatureEnchant:
                    Enchant CreatureEnchant = Context.SelfCreature.Creature.Enchant;
                    if ((BattleAbilitiesAllowed || RequirementName == ActionPanelBattleEndPhase.RequirementName) && CreatureEnchant != null && CreatureEnchant.Skill != null)
                    {
                        AddSharedSkillActivation(ListSkillActivation, CreatureEnchant.Skill, RequirementName);
                    }
                    break;

                case AbilitySources.PlayerEnchant:
                    Player CreatureOwner = Context.SelfCreature.Owner;
                    if (BattleAbilitiesAllowed && CreatureOwner != null && CreatureOwner.Enchant != null && CreatureOwner.Enchant.Skill != null)
                    {
                        AddSharedSkillActivation(ListSkillActivation, CreatureOwner.Enchant.Skill, RequirementName);
                    }
                    break;

                case AbilitySources.Item:
                    Card EquippedItem = Context.SelfCreature.Item;
                    if (BattleAbilitiesAllowed && EquippedItem != null && EquippedItem.KeepsAbilitiesWhenEquipped())
                    {
                        Card PreviousSkillSourceItem = Context.ActiveSkillItem;
                        Context.ActiveSkillItem = EquippedItem;
                        AddSourceActivation(ListSkillActivation, EquippedItem.GetAvailableActivation(RequirementName), EquippedItem, true, RequirementName);
                        Context.ActiveSkillItem = PreviousSkillSourceItem;
                    }
                    break;

                case AbilitySources.World:
                    if (BattleAbilitiesAllowed && Context.ActiveWorldEnchant != null && Context.ActiveWorldEnchant.BattleEnchant != null)
                    {
                        AddSharedSkillActivation(ListSkillActivation, Context.ActiveWorldEnchant.BattleEnchant.Skill, RequirementName);
                    }
                    break;

                case AbilitySources.Weather:
                    if (BattleAbilitiesAllowed && Context.ActiveWeatherAbility != null)
                    {
                        foreach (BaseAutomaticSkill WeatherSkill in Context.ActiveWeatherAbility.ListActiveSkill)
                        {
                            AddSharedSkillActivation(ListSkillActivation, WeatherSkill, RequirementName);
                        }
                    }
                    break;
            }

            return ListSkillActivation;
        }

        private void AddSupportCreatureActivation(List<SkillActivationContext> ListSkillActivation, string RequirementName)
        {
            Card SupportCreature = Context.SelfCreature.Item;
            if (!(SupportCreature is CreatureCard) || SupportCreature.KeepsAbilitiesWhenEquipped())
            {
                return;
            }

            if (RequirementName == ActionPanelBattleProtectionPhase.RequirementName)
            {
                //The permanent abilities start with the first phase that follows the choice of the items.
                AddSourceActivation(ListSkillActivation, SupportCreature.GetAvailableActivation(SorcererStreetOnCreateRequirement.Name), SupportCreature, true, RequirementName);
            }

            AddSourceActivation(ListSkillActivation, SupportCreature.GetAvailableActivation(RequirementName), SupportCreature, true, RequirementName);
        }

        private static void AddSharedSkillActivation(List<SkillActivationContext> ListSkillActivation, BaseAutomaticSkill SharedSkill, string RequirementName)
        {
            List<BaseSkillActivation> ListActivation = SharedSkill.GetAvailableActivation(RequirementName);
            if (ListActivation == null || ListActivation.Count == 0)
            {
                return;
            }

            Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation = new Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>>();
            DicSkillActivation.Add(SharedSkill, ListActivation);
            AddSourceActivation(ListSkillActivation, DicSkillActivation, null, false, RequirementName);
        }

        private static void AddSourceActivation(List<SkillActivationContext> ListSkillActivation, Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation,
            Card SkillSourceItem, bool IsSkillUserAbility, string RequirementName)
        {
            if (DicSkillActivation.Count > 0)
            {
                ListSkillActivation.Add(new SkillActivationContext(DicSkillActivation, SkillSourceItem, IsSkillUserAbility, RequirementName));
            }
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

                Context.BoostTerritory = BoostCreatureTerritory;
                Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation = BoostCreatureTerritory.DefendingCreature.GetAvailableActivation(RequirementName);
                Context.BoostTerritory = null;
                if (DicSkillActivation.Count > 0)
                {
                    ListSkillActivation.Add(new SkillActivationContext(DicSkillActivation, null, false, RequirementName));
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
    }
}
