using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TeleportPlayerEffect : SorcererStreetEffect
    {
        public enum Destinations { Vacant, Fire, Water, Earth, Air, Special, Castle }

        public static string Name = "Sorcerer Street Teleport Player";


        private Destinations _Destination;

        public TeleportPlayerEffect()
            : base(Name, false)
        {
        }

        public TeleportPlayerEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            Destination = (Destinations)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)Destination);
        }

        public override bool CanActivate()
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return (Destination == Destinations.Castle || SpellContext.Target == SpellContext.SpellUser) && EligibleDestinations(SpellContext.Target).Count > 0;
        }

        public override bool PreviewForAI()
        {
            AISpellPreview Preview = Params.AISpellPreview;
            Player TargetPlayer = Preview.SpellContext.Target;
            Player SpellUser = Preview.SpellContext.SpellUser;
            if (Destination != Destinations.Castle && TargetPlayer != SpellUser)
            {
                return false;
            }

            IReadOnlyList<TerrainSorcererStreet> ListDestination = EligibleDestinations(TargetPlayer);
            if (ListDestination.Count == 0)
            {
                return true;
            }

            if (TargetPlayer != SpellUser && TargetPlayer.TeamIndex == SpellUser.TeamIndex)
            {
                Preview.TargetExcludedByAI = true;
                return true;
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(decimal.ToInt64(decimal.Truncate(GetLandingGoldValueForAI(Preview, ListDestination))));
            return true;
        }

        // What the spell user gains when the target lands on one of the destinations instead of rolling from where it stands.
        private decimal GetLandingGoldValueForAI(AISpellPreview Preview, IReadOnlyList<TerrainSorcererStreet> ListDestination)
        {
            SorcererStreetMap Map = Params.Map;
            Player TargetPlayer = Preview.SpellContext.Target;
            Player SpellUser = Preview.SpellContext.SpellUser;
            AIMovementForecast SpellUserForecast = Preview.GetMovementForecastForAI(Map, SpellUser);
            Player.PlayerAbilities SpellUserAbilities = SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal SpellUserRollValue = SpellUserForecast.GetExpectedRollValue(SpellUserAbilities);
            int SpellUserGoldAfterCast = Preview.ResourceEstimates.SpellUserGold;
            if (TargetPlayer == SpellUser)
            {
                return SpellUserForecast.GetExpectedTransportValue(ListDestination, SpellUserGoldAfterCast) - SpellUserRollValue;
            }

            AIMovementForecast TargetForecast = Preview.GetMovementForecastForAI(Map, TargetPlayer);
            Player.PlayerAbilities TargetAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal RelocatedRollValue = 0;
            foreach (TerrainSorcererStreet LandingTerritory in ListDestination)
            {
                RelocatedRollValue += TargetForecast.GetExpectedRollValue(TargetAbilities, LandingTerritory.WorldPosition, DirectionNone);
            }

            TerrainSorcererStreet SpellUserTerritory = Map.GetTerrain(SpellUser.GamePiece.Position);
            decimal SpellUserLandingValue = SpellUserForecast.GetImmediateLandingValue(SpellUserTerritory, SpellUserGoldAfterCast);

            return SpellUserLandingValue - SpellUserRollValue + TargetForecast.GetExpectedRollValue(TargetAbilities) - RelocatedRollValue / ListDestination.Count;
        }

        public IReadOnlyList<TerrainSorcererStreet> EligibleDestinations(Player Target)
        {
            return EligibleDestinations(Params.Map, Target, Destination);
        }

        public static IReadOnlyList<TerrainSorcererStreet> EligibleDestinations(SorcererStreetMap Map, Player Target, Destinations Destination)
        {
            if (Destination == Destinations.Castle)
            {
                TerrainSorcererStreet Castle = CastleTerrain.FindCastle(Map);
                if (Castle == null)
                {
                    return Array.Empty<TerrainSorcererStreet>();
                }
                return new TerrainSorcererStreet[] { Castle };
            }

            TerrainSorcererStreet StartingTerritory = Map.GetTerrain(Target.GamePiece.Position);
            if (StartingTerritory == null)
            {
                return Array.Empty<TerrainSorcererStreet>();
            }

            Area StartingArea = null;
            if (Destination != Destinations.Special)
            {
                StartingArea = Map.GetTerrainArea(StartingTerritory);
                if (StartingArea == null)
                {
                    return Array.Empty<TerrainSorcererStreet>();
                }
            }

            HashSet<TerrainSorcererStreet> VisitedTerritory = new HashSet<TerrainSorcererStreet> { StartingTerritory };
            List<TerrainSorcererStreet> ListTerritoryAtDistance = new List<TerrainSorcererStreet> { StartingTerritory };
            while (ListTerritoryAtDistance.Count > 0)
            {
                List<TerrainSorcererStreet> ListNextTerritory = new List<TerrainSorcererStreet>();
                List<TerrainSorcererStreet> ListEligibleTerritory = new List<TerrainSorcererStreet>();
                foreach (TerrainSorcererStreet Territory in ListTerritoryAtDistance)
                {
                    foreach (TerrainSorcererStreet NextTerritory in ActionPanelMovementPhase.GetNextTerrains(Map, Territory.WorldPosition, DirectionNone, false).Values)
                    {
                        if ((StartingArea == null || StartingArea.ListTerrainInArea.Contains(NextTerritory)) && VisitedTerritory.Add(NextTerritory))
                        {
                            ListNextTerritory.Add(NextTerritory);
                            if (IsEligibleTeleportDestination(Map, NextTerritory, Destination))
                            {
                                ListEligibleTerritory.Add(NextTerritory);
                            }
                        }
                    }
                }
                if (ListEligibleTerritory.Count > 0)
                {
                    return ListEligibleTerritory;
                }
                ListTerritoryAtDistance = ListNextTerritory;
            }
            return Array.Empty<TerrainSorcererStreet>();
        }

        private static bool IsEligibleTeleportDestination(SorcererStreetMap Map, TerrainSorcererStreet Terrain, Destinations Destination)
        {
            string Type = Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex];
            switch (Destination)
            {
                case Destinations.Fire:
                    return Type == TerrainSorcererStreet.FireElement;

                case Destinations.Water:
                    return Type == TerrainSorcererStreet.WaterElement;

                case Destinations.Earth:
                    return Type == TerrainSorcererStreet.EarthElement;

                case Destinations.Air:
                    return Type == TerrainSorcererStreet.AirElement;

                case Destinations.Special:
                    return Terrain is CastleTerrain || Terrain is TowerTerrain || Terrain is ShrineTerrain || Terrain is TempleTerrain || Terrain is FortuneTellerTerrain;

                case Destinations.Vacant:
                    return Terrain is ElementalTerrain && Terrain.PlayerOwner == null && Terrain.DefendingCreature == null;

                default:
                    return false;
            }
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            Player TransportedPlayer = TargetSpellContext.Target;
            IReadOnlyList<TerrainSorcererStreet> ListDestination = EligibleDestinations(TransportedPlayer);
            if ((Destination != Destinations.Castle && TransportedPlayer != TargetSpellContext.SpellUser) || ListDestination.Count == 0)
            {
                return null;
            }

            TerrainSorcererStreet DestinationTerritory = ListDestination[RandomHelper.Next(ListDestination.Count)];
            TransportedPlayer.GamePiece.SetPosition(Params.Map.GetFinalPosition(DestinationTerritory.WorldPosition) + new Vector3(Params.Map.TileSize.X / 2, Params.Map.TileSize.Y / 2, 0));

            TransportedPlayer.GamePiece.Direction = DirectionNone;
            if (ListDestination.Count > 1)
            {
                SorcererStreetAudio.PlayWarp(Params.Map);
            }
            else
            {
                SorcererStreetAudio.PlayRouteChanged(Params.Map);
            }
            TargetSpellContext.FollowUp.QueueSpellUserLanding();
            return "Transported to " + DestinationTerritory.GridPosition;
        }

        protected override BaseEffect DoCopy()
        {
            return new TeleportPlayerEffect(Params) { Destination = Destination };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            Destination = ((TeleportPlayerEffect)Copy).Destination;
        }

        #region Properties

        [Category("Effects")]
        [Description("The type of map space the player can teleport to.")]
        [DefaultValue(Destinations.Vacant)]
        public Destinations Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

        #endregion
    }
}
