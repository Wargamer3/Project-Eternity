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
        public bool IsSimulation;//A battle that the AI plays to choose. It is never shown, so its effects load no images.
        public new SorcererStreetMap Map;

        public static readonly ConcurrentDictionary<string, SorcererStreetBattleParams> DicParams = new ConcurrentDictionary<string, SorcererStreetBattleParams>();
        public AIEffectPreview AIEffectPreview { get; set; }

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
            AIEffectPreview = null;
        }

        public void ReplaceSelfCreature(CreatureCard TransformationCreature, bool IsTemporary)
        {
            ReplaceBattleCreature(GlobalContext.SelfCreature, TransformationCreature, IsTemporary);
        }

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
            CreatureCard ReplacementCreature = (CreatureCard)Template.Copy(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            ReplacementCreature.GamePiece.SetPosition(Combatant.Creature.GamePiece.Position);
            if (Combatant.FinalHP <= 0)
            {
                ReplaceDefeatedBattleCreature(Combatant, ReplacementCreature);
                return;
            }

            bool IsInvader = Combatant == GlobalContext.InvaderCreature;
            CreatureCard OriginalCreature = Combatant.Creature;
            CreatureCard StationedCreature = Combatant.OriginalCreature;
            ReplacementCreature.Enchant = OriginalCreature.Enchant;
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
                if (Map == null)
                {
                    BattleTerritory.DefendingCreature = ReplacementCreature;
                }
                else
                {
                    Map.ReplaceDefendingCreature(BattleTerritory, ReplacementCreature);
                }
            }
        }

        private void ReplaceDefeatedBattleCreature(BattleCreatureInfo DefeatedCreature, CreatureCard ReplacementCreature)
        {
            CreatureCard OriginalCreature = DefeatedCreature.Creature;
            Player CreatureOwner = DefeatedCreature.Owner;
            TerrainSorcererStreet StationTerritory = null;
            if (DefeatedCreature == GlobalContext.DefenderCreature)
            {
                StationTerritory = GlobalContext.BattleTerritory;
            }
            else if (Map != null && Map.ActiveSpellInvasion != null)
            {
                StationTerritory = Map.ActiveSpellInvasion.Source;
            }

            if (StationTerritory != null && ((StationTerritory.DefendingCreature != null && StationTerritory.DefendingCreature != OriginalCreature)
                || (StationTerritory.PlayerOwner != null && StationTerritory.PlayerOwner != CreatureOwner)))
            {
                return;
            }

            ReplacementCreature.ClearAbilities();
            ReplacementCreature.InitBattleBonuses();
            if (StationTerritory != null)
            {
                if (Map == null)
                {
                    StationTerritory.DefendingCreature = ReplacementCreature;
                }
                else
                {
                    if (StationTerritory.DefendingCreature == OriginalCreature)
                    {
                        Map.KillCreature(StationTerritory);
                    }

                    Map.PlaceSpellCreature(StationTerritory, CreatureOwner, ReplacementCreature);
                }
            }

            DefeatedCreature.Creature = ReplacementCreature;
            DefeatedCreature.LandHP = 0;
            DefeatedCreature.BonusHP = 0;
            DefeatedCreature.BonusST = 0;
            DefeatedCreature.TemporarilyTransformed = false;
            DefeatedCreature.OriginalCreature = null;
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
