using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetBattleParams : BattleParams
    {
        private SorcererStreetEffectCatalog EffectCatalog;

        public readonly new SorcererStreetBattleContext GlobalContext;
        public readonly SorcererStreetPlayerContext GlobalPlayerContext;
        public SquadPERContext GlobalSquadContext;
        public SquadPERParams SquadParams;
        public AttackPERContext GlobalAttackContext;
        public AttackPERParams AttackParams;
        public SpellActivationContext GlobalSpellContext;

        public bool RememberEffects;
        public new SorcererStreetMap Map;

        public static readonly ConcurrentDictionary<string, SorcererStreetBattleParams> DicParams = new ConcurrentDictionary<string, SorcererStreetBattleParams>();
        public AISpellPreview AISpellPreview { get; set; }

        public SorcererStreetBattleParams()
            : base()
        {
            RememberEffects = true;
            GlobalContext = new SorcererStreetBattleContext();
            GlobalPlayerContext = new SorcererStreetPlayerContext();
        }

        public SorcererStreetBattleParams(SorcererStreetBattleContext GlobalContext)
            : this(GlobalContext, null)
        {
        }

        public SorcererStreetBattleParams(SorcererStreetBattleContext GlobalContext, SorcererStreetBattleParams CatalogOwner)
            : base()
        {
            RememberEffects = true;
            this.GlobalContext = GlobalContext;
            GlobalPlayerContext = new SorcererStreetPlayerContext();

            if (CatalogOwner != null)
            {
                EffectCatalog = CatalogOwner.GetEffectCatalog();
            }

            LoadEffects();
            LoadSkillRequirements();
            LoadAutomaticSkillActivation();
            LoadManualSkillActivation();
        }

        public void Reset()
        {
            GlobalContext.Reset();
            GlobalPlayerContext.Reset();
            GlobalSpellContext = null;
            AISpellPreview = null;
        }

        public void ReplaceSelfCreature(CreatureCard TransformationCreature, bool IsTemporary)
        {
            ReplaceBattleCreature(GlobalContext.SelfCreature, TransformationCreature, IsTemporary);
        }

        /// <summary>A battle the AI rehearses, or one played in the battle tester, has no board: its dead creatures have nowhere to be removed from.</summary>
        public void RemoveDeadBattleCreaturesFromBoard()
        {
            if (Map != null)
            {
                Map.RemoveDeadBattleCreatures();
            }
        }

        public void ReplaceOtherCreature(CreatureCard TransformationCreature, bool IsTemporary)
        {
            ReplaceBattleCreature(GlobalContext.OpponentCreature, TransformationCreature, IsTemporary);
        }

        private void ReplaceBattleCreature(BattleCreatureInfo Combatant, CreatureCard Template, bool IsTemporary)
        {
            bool IsInvader = Combatant == GlobalContext.InvaderCreature;
            CreatureCard OriginalCreature = Combatant.Creature;
            CreatureCard StationedCreature = Combatant.OriginalCreature;
            CreatureCard ReplacementCreature = (CreatureCard)Template.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            ReplacementCreature.GamePiece.SetPosition(OriginalCreature.GamePiece.Position);
            ReplacementCreature.Enchant = OriginalCreature.Enchant;
            // A creature transformed a second time keeps the first card it had.
            if (IsTemporary && !Combatant.TemporarilyTransformed)
            {
                Combatant.OriginalCreature = OriginalCreature;
            }

            Combatant.TemporarilyTransformed = Combatant.TemporarilyTransformed || IsTemporary;

            Combatant.Creature = ReplacementCreature;
            EnchantHelper.ReapplyCreatureAbilities(GlobalContext, Combatant);
            ReplacementCreature.InitBattleBonuses();
            GlobalContext.BattleSuppression.SuppressMaterializedAbilities(ReplacementCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle), GlobalContext.EndBattleAbilitiesAllowed);
            TerrainSorcererStreet BattleTerritory = GlobalContext.BattleTerritory;
            if (!IsInvader && !Combatant.TemporarilyTransformed && BattleTerritory != null && (BattleTerritory.DefendingCreature == OriginalCreature || StationedCreature != null
                && BattleTerritory.DefendingCreature == StationedCreature))
            {
                BattleTerritory.DefendingCreature = ReplacementCreature;
            }
        }

        private SorcererStreetEffectCatalog GetEffectCatalog()
        {
            if (EffectCatalog == null)
            {
                EffectCatalog = new SorcererStreetEffectCatalog();
            }
            return EffectCatalog;
        }

        protected override void LoadEffects()
        {
            foreach (BaseEffect LoadedEffect in ReflectionHelper.GetObjectsFromBaseTypes<BaseEffect>(typeof(SorcererStreetEffect), GetEffectCatalog().ArrayType, this))
            {
                DicEffect.Add(LoadedEffect.EffectTypeName, LoadedEffect);
            }
        }

        protected override void LoadSkillRequirements()
        {
            OnCreatedRequirement OnCreated = new OnCreatedRequirement();
            DicRequirement.Add(BaseSkillRequirement.OnCreatedRequirementName, OnCreated);
            DicRequirement.Add("Sorcerer Street Global Ability", OnCreated);
            DicRequirement.Add(SorcererStreetOnCreateRequirement.Name, new SorcererStreetOnCreateRequirement(this));
            DicRequirement.Add(SorcererStreetEnchantPhaseRequirement.Name, new SorcererStreetEnchantPhaseRequirement());
            DicRequirement.Add(ActionPanelBattleProtectionPhase.RequirementName, new SorcererStreetBeforeBattleStartRequirement());

            foreach (BaseSkillRequirement LoadedRequirement in ReflectionHelper.GetObjectsFromBaseTypes<BaseSkillRequirement>(typeof(SorcererStreetRequirement), GetEffectCatalog().ArrayType, this))
            {
                DicRequirement.Add(LoadedRequirement.SkillRequirementName, LoadedRequirement);
            }
        }

        protected override void LoadAutomaticSkillActivation()
        {
            foreach (AutomaticSkillTargetType LoadedAutomaticTarget in ReflectionHelper.GetObjectsFromBaseTypes<AutomaticSkillTargetType>(
                typeof(SorcererStreetAutomaticTargetType), GetEffectCatalog().ArrayType,
                this))
            {
                DicAutomaticSkillTarget.Add(LoadedAutomaticTarget.TargetType, LoadedAutomaticTarget);
            }

            DicAutomaticSkillTarget.Add(EffectActivationExecuteOnly.Name, new EffectActivationExecuteOnly());
        }

        protected override void LoadManualSkillActivation()
        {
            foreach (ManualSkillTarget LoadedManualTarget in ReflectionHelper.GetObjectsFromBaseTypes<ManualSkillTarget>(typeof(ManualSkillTarget), GetEffectCatalog().ArrayType, this))
            {
                DicManualSkillTarget.Add(LoadedManualTarget.TargetType, LoadedManualTarget);
            }
        }
    }
}
