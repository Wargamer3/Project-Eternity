using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleCreatureRelocation
    {
        public static void RelocateDisplacedCreatures(SorcererStreetMap Map)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            RelocateDisplacedCreature(Map, Battle, Battle.InvaderCreature);
            RelocateDisplacedCreature(Map, Battle, Battle.DefenderCreature);
            Map.UpdateTotalMagic();
        }

        public static void SendSurvivingInvaderToHand(BattleCreatureInfo Invader)
        {
            if (Invader.Creature.CurrentHP > 0 && !Invader.DisplacedFromBattle)
            {
                Invader.DisplacedFromBattle = true;
                Invader.ExitDestination = SorcererStreetBattleContext.BattleExitDestinations.Hand;
            }
        }

        public static void ReturnDisplacedCreatureToHand(SorcererStreetBattleContext Battle, BattleCreatureInfo DisplacedCreature, SorcererStreetBattleParams Params)
        {
            if (DisplacedCreature == null || !DisplacedCreature.DisplacedFromBattle || DisplacedCreature.DisplacementResolved
                || DisplacedCreature.ExitDestination == SorcererStreetBattleContext.BattleExitDestinations.VacantLand)
            {
                return;
            }

            DisplacedCreature.DisplacementResolved = true;
            Player HandOwner = GetExitHandOwner(Battle, DisplacedCreature);
            if (HandOwner.ListCardInHand.Count < 6)
            {
                CreatureCard ReturnedCreature = (CreatureCard)DisplacedCreature.Creature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                ReturnedCreature.Enchant = null;
                ReturnedCreature.ClearAbilities();
                HandOwner.ListCardInHand.Add(ReturnedCreature);
                return;
            }

            DisplacedCreature.Creature.CurrentHP = 0;
            if (Params.Map != null)
            {
                Params.Map.RecordCreatureDeath(DisplacedCreature.Creature);
            }
            else
            {
                Battle.TotalCreaturesDestroyed++;
            }
        }

        private static Player GetExitHandOwner(SorcererStreetBattleContext Battle, BattleCreatureInfo DisplacedCreature)
        {
            if (DisplacedCreature.ExitDestination != SorcererStreetBattleContext.BattleExitDestinations.OpposingHand)
            {
                return DisplacedCreature.Owner;
            }

            if (DisplacedCreature == Battle.InvaderCreature)
            {
                return Battle.DefenderCreature.Owner;
            }

            return Battle.InvaderCreature.Owner;
        }

        private static void RelocateDisplacedCreature(SorcererStreetMap Map, SorcererStreetBattleContext Battle, BattleCreatureInfo DisplacedCreature)
        {
            if (DisplacedCreature == null || !DisplacedCreature.DisplacedFromBattle || DisplacedCreature.DisplacementResolved)
            {
                return;
            }

            foreach (TerrainSorcererStreet OccupiedTerritory in Map.ListSummonedCreature)
            {
                if (OccupiedTerritory.DefendingCreature == DisplacedCreature.Creature)
                {
                    Map.RemoveSummonedCreature(OccupiedTerritory);
                    break;
                }
            }

            if (DisplacedCreature.ExitDestination != SorcererStreetBattleContext.BattleExitDestinations.VacantLand)
            {
                ReturnDisplacedCreatureToHand(Battle, DisplacedCreature, Map.SorcererStreetParams);
                return;
            }

            DisplacedCreature.DisplacementResolved = true;
            List<TerrainSorcererStreet> ListVacantTerritory = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet LayerTerritory in ActiveLayer.ArrayTerrain)
                {
                    if (LayerTerritory != null && LayerTerritory.DefendingCreature == null && TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[LayerTerritory.TerrainTypeIndex]))
                    {
                        ListVacantTerritory.Add(LayerTerritory);
                    }
                }
            }

            if (ListVacantTerritory.Count == 0)
            {
                DisplacedCreature.Creature.CurrentHP = 0;
                Map.RecordCreatureDeath(DisplacedCreature.Creature);
                return;
            }

            TerrainSorcererStreet DestinationTerritory = ListVacantTerritory[RandomHelper.Next(ListVacantTerritory.Count)];
            DisplacedCreature.Creature.Enchant = null;
            DisplacedCreature.Creature.ClearAbilities();
            Map.PlaceSpellCreature(DestinationTerritory, DisplacedCreature.Owner, DisplacedCreature.Creature);
            if (DisplacedCreature == Battle.DefenderCreature)
            {
                Map.LandEffects.StartEffect(DestinationTerritory, LandEffectHelper.CreatureRelocationLandingAsset);
                Map.CreatureActions.StartAction(DisplacedCreature.Creature, new CreatureAction(CreatureAction.Animations.FallFromSky));
                SorcererStreetAudio.PlayCreatureLanding(Map);
            }
            else
            {
                CreaturePlacementAnimation.Start(Map, DestinationTerritory, DisplacedCreature.Creature);
                ActionPanelTerrainChange.ChangeMorphLandElement(Map, DestinationTerritory, DisplacedCreature.Creature);
            }
        }
    }
}
