using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class MapSpellCast
    {
        private const int ForgetHostileSpellUserPercent = 50;

        private readonly SorcererStreetMap Map;
        public readonly Player SpellUser;
        private readonly int SpellUserIndex;
        public readonly SpellCard.SpellTypes CastingSpellType;
        private readonly SpellSource Source;
        private readonly Card[] ArrayCardToDiscard;
        protected SpellActivationContext TargetSpellContext;
        private readonly SpellCastFollowUp FollowUp;
        private bool EffectsApplied;

        public Vector3 SpellOrigin
        {
            get
            {
                return Source.Origin;
            }
        }

        public SpellAnimationSettings SourceAnimationSettings
        {
            get
            {
                return Source.AnimationSettings;
            }
        }

        protected MapSpellCast(SorcererStreetMap Map, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            this.Map = Map;
            this.TargetSpellContext = TargetSpellContext;
            SpellUser = TargetSpellContext.SpellUser;
            SpellUserIndex = Map.ListPlayer.IndexOf(SpellUser);
            CastingSpellType = TargetSpellContext.SpellType;
            Source = TargetSpellContext.Source;
            FollowUp = new SpellCastFollowUp(Map);
            TargetSpellContext.FollowUp = FollowUp;
            if (TargetSpellContext.ListDiscardedCard != null)
            {
                ListDiscardedCard = TargetSpellContext.ListDiscardedCard;
            }

            ArrayCardToDiscard = new Card[ListDiscardedCard.Count];
            for (int C = 0; C < ListDiscardedCard.Count; C++)
            {
                ArrayCardToDiscard[C] = ListDiscardedCard[C];
            }
        }

        public void MakeEffectChoices(ManualSkill Spell)
        {
            Map.SorcererStreetParams.GlobalSpellContext = TargetSpellContext;
            foreach (SorcererStreetEffect ActiveEffect in Spell.ListEffect)
            {
                ActiveEffect.MakeChoiceBeforeSpellAnimation();
            }
        }

        public SpellAnimationSettings GetAnimationSettings()
        {
            SpellAnimationSettings ActiveSpellAnimationSettings = SourceAnimationSettings;
            if (ActiveSpellAnimationSettings != null && TargetSpellContext.TerrainType != null)
            {
                return Map.TerrainHolder.GetTerrainChangeAnimationSettings(ActiveSpellAnimationSettings, TargetSpellContext.TerrainType);
            }

            return ActiveSpellAnimationSettings;
        }

        public bool PayCostsAndApplyEffects()
        {
            SorcererStreetPlayerContext PlayerContext = Map.GlobalPlayerContext;
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            Params.GlobalSpellContext = TargetSpellContext;
            PlayerContext.SetPlayer(SpellUserIndex, SpellUser);

            int CastingCost = Source.GetCastingCost(Map);
            bool SpellCanBeCast = SpellUser.Gold >= CastingCost && Source.CanPayCosts(Map, ArrayCardToDiscard) && CanApplySpell();
            if (SpellCanBeCast)
            {
                Source.PayCosts(Map, CastingCost, ArrayCardToDiscard);
                if (TargetSpellContext.HandSpell != null && SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LosesNextSpell)
                {
                    SpellUser.Enchant = null;
                    SpellUser.ClearAbilities();
                }
                else
                {
                    Params.GlobalSpellContext = TargetSpellContext;
                    RememberHostileSpellAI();
                    ExecuteSpell();
                }
                Source.FinishCast(Map);
            }

            if (!SpellCanBeCast)
            {
                return false;
            }

            EffectsApplied = true;
            Map.UpdateTotalMagic();
            return true;
        }

        public static bool AllowsTerrainSpell(SorcererStreetMap Map, ManualSkill Spell, TerrainSorcererStreet TargetTerritory, SpellCard.SpellTypes SpellType, bool IsSingleTarget)
        {
            if (Spell == null || TargetTerritory == null || TargetTerritory.DefendingCreature == null || EnchantHelper.RemovesEnchantments(Spell))
            {
                return true;
            }

            CreatureCard TargetCreature = TargetTerritory.DefendingCreature;
            CardAbilities TargetAbilities = TargetCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (IsSingleTarget && IsProtectedFromSingleTargetSpells(Map, TargetCreature, TargetTerritory.PlayerOwner))
            {
                return false;
            }

            bool IsEnchantment = SpellType == SpellCard.SpellTypes.SingleEnchant || SpellType == SpellCard.SpellTypes.MultiEnchant;
            if (!IsEnchantment)
            {
                return true;
            }

            bool HasOwnerProtection = TargetCreature.Enchant != null && TargetTerritory.PlayerOwner != null
                && TargetTerritory.PlayerOwner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CreatureEnchantProtection;

            return !TargetAbilities.TargetEnchantProtection && !HasOwnerProtection;
        }

        public static bool IsProtectedFromSingleTargetSpells(SorcererStreetMap Map, CreatureCard TargetCreature, Player CreatureOwner)
        {
            if (TargetCreature.Enchant != null && Map.GetGlobalCreatureAbilities().ProtectEnchantedCreatures)
            {
                return true;
            }

            if (CreatureOwner != null && CreatureOwner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TerritoryTargetProtection)
            {
                return true;
            }

            return TargetCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TargetProtection
                && !TargetCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
        }

        public static bool IsProtectedFromTargetingSpells(SorcererStreetMap Map, Player TargetPlayer, ManualSkill Spell)
        {
            if (EnchantHelper.RemovesEnchantments(Spell))
            {
                return false;
            }

            return TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TargetProtection || Map.GetGlobalCreatureAbilities().ProtectPlayersFromSpells;
        }

        public static bool MeetsSpellRequirements(SorcererStreetMap Map, ManualSkill Spell, SpellActivationContext SpellContext)
        {
            CreatureCard TargetCreature = null;
            if (SpellContext.Terrain != null)
            {
                TargetCreature = SpellContext.Terrain.DefendingCreature;
            }

            int TargetPlayerIndex = Map.ListPlayer.IndexOf(SpellContext.Target);
            if (TargetPlayerIndex < 0)
            {
                TargetPlayerIndex = Map.ListPlayer.IndexOf(SpellContext.SpellUser);
            }

            SorcererStreetBattleContext ActiveBattleContext = Map.GlobalSorcererStreetBattleContext;
            ActiveBattleContext.SetMapEffectTarget(Map, TargetCreature, TargetPlayerIndex, SpellContext.Terrain, TargetCreature, TargetPlayerIndex);
            ActiveBattleContext.SpellContext = SpellContext;
            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
            Map.GlobalPlayerContext.SetPlayer(TargetPlayerIndex, Map.ListPlayer[TargetPlayerIndex]);

            bool SpellRequirementsMet = true;
            foreach (BaseSkillRequirement SpellRequirement in Spell.ListRequirement)
            {
                if (!SpellRequirement.CanActivatePassive())
                {
                    SpellRequirementsMet = false;
                    break;
                }
            }

            return SpellRequirementsMet;
        }

        public static bool CanActivateSpellEffects(SorcererStreetMap Map, ManualSkill Spell, SpellActivationContext SpellContext)
        {
            CreatureCard TargetCreature = null;
            if (SpellContext.Terrain != null)
            {
                TargetCreature = SpellContext.Terrain.DefendingCreature;
            }

            int TargetPlayerIndex = Map.ListPlayer.IndexOf(SpellContext.Target);
            SorcererStreetBattleContext ActiveBattleContext = Map.GlobalSorcererStreetBattleContext;
            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
            ActiveBattleContext.SetMapEffectTarget(Map, TargetCreature, TargetPlayerIndex, SpellContext.Terrain, TargetCreature, TargetPlayerIndex);
            ActiveBattleContext.SpellContext = SpellContext;
            Map.GlobalPlayerContext.SetPlayer(TargetPlayerIndex, SpellContext.Target);
            foreach (BaseEffect ActiveEffect in Spell.ListEffect)
            {
                if (!ActiveEffect.CanActivate())
                {
                    return false;
                }
            }

            return true;
        }

        protected virtual bool CanApplySpell()
        {
            return true;
        }

        protected abstract void ExecuteSpell();

        private void RememberHostileSpellAI()
        {
            if (SpellUser.LastHostileSpellUser != null && RandomHelper.Next(100) < ForgetHostileSpellUserPercent)
            {
                SpellUser.LastHostileSpellUser = null;
            }

            Player SpellTarget = TargetSpellContext.Target;
            if (TargetSpellContext.Terrain != null && TargetSpellContext.Terrain.PlayerOwner != null)
            {
                SpellTarget = TargetSpellContext.Terrain.PlayerOwner;
            }

            if (SpellTarget != null && SpellTarget.TeamIndex != SpellUser.TeamIndex)
            {
                SpellTarget.LastHostileSpellUser = SpellUser;
            }
        }

        public void ShowCastFailure()
        {
            if (SpellUser.Gold < Source.GetCastingCost(Map))
            {
                SorcererStreetAudio.PlayInsufficientMagic(Map);
            }
            else
            {
                SorcererStreetAudio.PlaySpellMissed(Map);
            }
            ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, TargetSpellContext.CastingCard, Source, "This spell can no longer be cast.");
        }

        public void FinishCreatureDeath(TerrainSorcererStreet Territory)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SpellActivationContext CreatureSpellContext = new SpellActivationContext(TargetSpellContext, Territory);
            Params.GlobalSpellContext = CreatureSpellContext;
            Map.KillCreature(Territory, CreatureSpellContext);

            Map.UpdateTotalMagic();
        }

        public void ContinueTurnAfterSpell()
        {
            if (FollowUp.SpellEnded)
            {
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellEndPhase(Map, TargetSpellContext));
        }
    }
}
