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
        internal SpellCastFollowUp ActiveSpellFollowUp;

        public bool RememberEffects;
        public new SorcererStreetMap Map;

        public static readonly ConcurrentDictionary<string, SorcererStreetBattleParams> DicParams;
        public AISpellPreview AISpellPreview { get; internal set; }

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

        internal SorcererStreetBattleParams(SorcererStreetBattleContext GlobalContext, SorcererStreetBattleParams CatalogOwner)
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

        static SorcererStreetBattleParams()
        {
            DicParams = new ConcurrentDictionary<string, SorcererStreetBattleParams>();
        }


        public bool CanActivateSpellOnTarget(ManualSkill Spell, ManualSkillTarget SpellTarget, SpellActivationContext SpellTargets)
        {
            SpellActivationContext PreviousSpell = GlobalSpellContext;
            GlobalSpellContext = SpellTargets;
            try
            {
                return SpellTarget.CanActivateOnTarget(Spell) && (SpellTargets.Terrain == null || Map.MeetsSpellRequirements(Spell, SpellTargets));
            }
            finally
            {
                GlobalSpellContext = PreviousSpell;
            }
        }

        public void Reset()
        {
            GlobalContext.Reset();
            GlobalPlayerContext.Reset();
            GlobalSpellContext = null;
            AISpellPreview = null;
            ActiveSpellFollowUp = null;
        }

        public void QueueSpellFollowUp(ActionPanel Panel)
        {
            if (ActiveSpellFollowUp != null)
            {
                ActiveSpellFollowUp.AddPanel(Panel);
            }
            else
            {
                Map.ListActionMenuChoice.Add(Panel);
            }
        }

        public void QueueSpellCreatureReturn(ActionPanelCreatureReturnPresentation Presentation)
        {
            if (ActiveSpellFollowUp != null)
            {
                ActiveSpellFollowUp.AddReturnPresentation(Presentation);
            }
            else
            {
                Map.ListActionMenuChoice.Add(Presentation);
            }
        }

        public void QueueSpellEffectChoice(ActionPanelSpellChoice Choice)
        {
            if (ActiveSpellFollowUp != null)
            {
                ActiveSpellFollowUp.AddEffectChoice(Choice);
            }
            else
            {
                Map.ListActionMenuChoice.Add(Choice);
            }
        }

        public void QueueSpellUserLanding(Player SpellUser)
        {
            if (ActiveSpellFollowUp != null)
            {
                ActiveSpellFollowUp.QueueSpellUserLanding();
            }
            else
            {
                Map.ListActionMenuChoice.Add(new ActionPanelSpellLanding(Map, Map.ListPlayer.IndexOf(SpellUser)));
            }
        }

        public void ReplaceSelfCreature(CreatureCard TransformationCreature, bool IsTemporary)
        {
            ReplaceBattleCreature(GlobalContext.SelfCreature, TransformationCreature, IsTemporary);
        }

        public void ReplaceOtherCreature(CreatureCard TransformationCreature, bool IsTemporary)
        {
            ReplaceBattleCreature(GlobalContext.OpponentCreature, TransformationCreature, IsTemporary);
        }

        private void ReplaceBattleCreature(BattleCreatureInfo Combatant, CreatureCard Template, bool IsTemporary)
        {
            bool IsInvader = Combatant == GlobalContext.InvaderCreature;
            if (Combatant == null || (!IsInvader && Combatant != GlobalContext.DefenderCreature))
            {
                throw new InvalidOperationException("Battle transformation requires an active combatant.");
            }

            CreatureCard OriginalCreature = Combatant.Creature;
            CreatureCard StationedCreature = GlobalContext.OriginalDefenderCreature;
            CreatureCard ReplacementCreature = (CreatureCard)Template.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            ReplacementCreature.GamePiece.SetPosition(OriginalCreature.GamePiece.Position);
            ReplacementCreature.Enchant = OriginalCreature.Enchant;
            if (IsInvader)
            {
                if (IsTemporary && !GlobalContext.InvaderCreatureTemporaryTransformation)
                {
                    GlobalContext.OriginalInvaderCreature = OriginalCreature;
                }
                GlobalContext.InvaderCreatureTemporaryTransformation = GlobalContext.InvaderCreatureTemporaryTransformation || IsTemporary;
            }
            else
            {
                if (IsTemporary && !GlobalContext.DefenderCreatureTemporaryTransformation)
                {
                    GlobalContext.OriginalDefenderCreature = OriginalCreature;
                }
                GlobalContext.DefenderCreatureTemporaryTransformation = GlobalContext.DefenderCreatureTemporaryTransformation || IsTemporary;
            }

            Combatant.Creature = ReplacementCreature;
            EnchantHelper.ReapplyCreatureAbilities(GlobalContext, Combatant);
            ReplacementCreature.InitBattleBonuses();
            GlobalContext.BattleSuppression.SuppressMaterializedAbilities(ReplacementCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle), GlobalContext.EndBattleAbilitiesAllowed);
            TerrainSorcererStreet BattleTerritory = GlobalContext.ActiveTerrain;
            if (!GlobalContext.DefenderCreatureTemporaryTransformation && !IsInvader && BattleTerritory != null && (BattleTerritory.DefendingCreature == OriginalCreature || StationedCreature != null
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
            foreach (BaseEffect Effect in ReflectionHelper.GetObjectsFromBaseTypes<BaseEffect>(typeof(SorcererStreetEffect), GetEffectCatalog().ArrayType, this))
            {
                DicEffect.Add(Effect.EffectTypeName, Effect);
            }
        }

        protected override void LoadSkillRequirements()
        {
            OnCreatedRequirement OnCreated = new OnCreatedRequirement();
            DicRequirement.Add(BaseSkillRequirement.OnCreatedRequirementName, OnCreated);
            DicRequirement.Add("Sorcerer Street Global Ability", OnCreated);
            DicRequirement.Add(SorcererStreetOnCreateRequirement.Name, new SorcererStreetOnCreateRequirement(this));
            DicRequirement.Add(BattleAttackRules.EnchantModifierRequirement, new SorcererStreetEnchantPhaseRequirement());
            DicRequirement.Add(BattleAttackRules.BeforeBattleStartRequirement, new SorcererStreetBeforeBattleStartRequirement());
            DicRequirement.Add(BattleAttackRules.PlayerTransformationRequirement, new SorcererStreetPlayerTransformationRequirement(this));
            DicRequirement.Add(BattleAttackRules.PlayerEnchantModifierRequirement, new SorcererStreetPlayerEnchantModifierRequirement(this));
            DicRequirement.Add(BattleAttackRules.CreatureBattleModifierRequirement, new SorcererStreetCreatureBattleModifierRequirement(this));

            foreach (BaseSkillRequirement Requirement in ReflectionHelper.GetObjectsFromBaseTypes<BaseSkillRequirement>(typeof(SorcererStreetRequirement), GetEffectCatalog().ArrayType, this))
            {
                DicRequirement.Add(Requirement.SkillRequirementName, Requirement);
            }
        }

        protected override void LoadAutomaticSkillActivation()
        {
            foreach (AutomaticSkillTargetType Target in ReflectionHelper.GetObjectsFromBaseTypes<AutomaticSkillTargetType>(typeof(SorcererStreetAutomaticTargetType), GetEffectCatalog().ArrayType,
                this))
            {
                DicAutomaticSkillTarget.Add(Target.TargetType, Target);
            }

            DicAutomaticSkillTarget.Add(EffectActivationExecuteOnly.Name, new EffectActivationExecuteOnly());
        }

        protected override void LoadManualSkillActivation()
        {
            foreach (ManualSkillTarget Target in ReflectionHelper.GetObjectsFromBaseTypes<ManualSkillTarget>(typeof(ManualSkillTarget), GetEffectCatalog().ArrayType, this))
            {
                DicManualSkillTarget.Add(Target.TargetType, Target);
            }
        }
    }
}
