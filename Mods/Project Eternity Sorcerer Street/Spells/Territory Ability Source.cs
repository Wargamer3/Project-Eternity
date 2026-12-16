using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TerritoryAbilitySource : SpellSource
    {
        public readonly Player CreatureOwner;
        public readonly TerrainSorcererStreet Terrain;
        public readonly CreatureCard AbilityCreature;
        public readonly ManualSkill Spell;
        public TerrainSorcererStreet AITargetTerritory;

        public override Vector3 Origin
        {
            get
            {
                return Terrain.WorldPosition;
            }
        }

        public override SpellAnimationSettings AnimationSettings
        {
            get
            {
                return AbilityCreature.TerritoryAnimationSettings;
            }
        }

        public override bool AllowsAnotherCast
        {
            get
            {
                return false;
            }
        }

        public TerritoryAbilitySource(Player CreatureOwner, TerrainSorcererStreet Terrain, ManualSkill Spell)
        {
            this.CreatureOwner = CreatureOwner;
            this.Terrain = Terrain;
            AbilityCreature = Terrain.DefendingCreature;
            this.Spell = Spell;
        }

        public override int GetCastingCost(SorcererStreetMap Map)
        {
            return Spell.ActivationCost;
        }

        public override bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard)
        {
            return Map.PendingTerritoryAbility == this && Terrain.PlayerOwner == CreatureOwner && Terrain.DefendingCreature == AbilityCreature && Map.ListSummonedCreature.Contains(Terrain)
                && CreatureOwner.ListSummonedCreature.Contains(Terrain) && Spell.ActivationCost >= 0 && !Map.GetGlobalCreatureAbilities().DisableTerritoryAbilities
                && Map.GlobalSorcererStreetBattleContext.SkillActivation.CanCreatureUseEffect(AbilityCreature, SorcererStreetBattleContext.EffectActivationPhases.Enchant);
        }

        public override void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard)
        {
            CreatureOwner.Gold -= CastingCost;
            Map.PendingTerritoryAbility = null;
        }

        public override void FinishCast(SorcererStreetMap Map)
        {
            if (AbilityCreature.SacrificeAfterSpell)
            {
                foreach (TerrainSorcererStreet SummonedTerritory in Map.ListSummonedCreature)
                {
                    if (SummonedTerritory.DefendingCreature == AbilityCreature)
                    {
                        if (SummonedTerritory.PlayerOwner == CreatureOwner)
                        {
                            AbilityCreature.CurrentHP = 0;
                            Map.KillCreature(SummonedTerritory);
                        }
                        break;
                    }
                }
            }

            AbilityCreature.SacrificeAfterSpell = false;
        }

        public override void EndTurnAction(SorcererStreetMap Map)
        {
            Map.EndPlayerPhase();
        }

        public override void CancelConfirmation(ActionPanel ConfirmationPanel)
        {
            ConfirmationPanel.CancelPanel();
        }

        public override void ReturnToSpellChoice(SorcererStreetMap Map)
        {
            List<ActionPanel> ListPanel = Map.ListActionMenuChoice.GetActionPanels();
            for (int P = ListPanel.Count - 1; P >= 0; P--)
            {
                ActionPanel OpenPanel = ListPanel[P];
                if (OpenPanel is ActionPanelUseTerritoryAbility)
                {
                    if (CreatureOwner.IsPlayerControlled)
                    {
                        OpenPanel.OnSelect();
                    }
                    else
                    {
                        Map.ListActionMenuChoice.Remove(OpenPanel);
                    }
                    break;
                }

                if (P > 0)
                {
                    Map.ListActionMenuChoice.Remove(OpenPanel);
                }
            }

            if (Map.PendingTerritoryAbility == this)
            {
                ActionPanelUseTerritoryAbility.CancelTerritoryAbility(Map);
            }
        }
    }
}
