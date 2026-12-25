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
        public enum Destinations { Vacant, Fire, Water, Earth, Air, Special, Castle, RandomLand, OwnLand, Checkpoint }

        public static string Name = "Sorcerer Street Teleport Player";

        private const int MaximumSearchDistance = 83;

        private Destinations _Destination;
        private bool _SearchWithinArea;
        private string _TravelAnimationPath;

        private sealed class SearchStep
        {
            public readonly TerrainSorcererStreet Territory;
            public readonly float Direction;

            public SearchStep(TerrainSorcererStreet Territory, float Direction)
            {
                this.Territory = Territory;
                this.Direction = Direction;
            }
        }

        public TeleportPlayerEffect()
            : base(Name, false)
        {
            _TravelAnimationPath = string.Empty;
        }

        public TeleportPlayerEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _TravelAnimationPath = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Destination = (Destinations)BR.ReadByte();
            _SearchWithinArea = BR.ReadBoolean();
            _TravelAnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Destination);
            BW.Write(_SearchWithinArea);
            BW.Write(_TravelAnimationPath);
        }

        public override void PreloadContent()
        {
            if (_TravelAnimationPath.Length > 0)
            {
                Params.Map.WorldAnimations.Preload(new List<string> { Params.Map.WorldAnimations.GetAnimationPath(_TravelAnimationPath) });
            }
        }

        public override bool CanActivate()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            SpellActivationContext SpellContext = Context.SpellContext;
            if (SpellContext != null && !CanTransportOtherPlayer() && SpellContext.Target != SpellContext.SpellUser)
            {
                return false;
            }

            return GetDestinations(Params.Map, Context.SelfCreature.Owner).Count > 0;
        }

        private bool CanTransportOtherPlayer()
        {
            return _Destination == Destinations.Castle || _Destination == Destinations.RandomLand;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AIEffectPreview Preview = Params.AIEffectPreview;
            Player TargetPlayer = Preview.SpellContext.Target;
            Player SpellUser = Preview.SpellContext.SpellUser;
            if (!CanTransportOtherPlayer() && TargetPlayer != SpellUser)
            {
                return false;
            }

            List<TerrainSorcererStreet> ListDestination = GetDestinations(Params.Map, TargetPlayer);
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

        private decimal GetLandingGoldValueForAI(AIEffectPreview Preview, List<TerrainSorcererStreet> ListDestination)
        {
            SorcererStreetMap Map = Params.Map;
            Player TargetPlayer = Preview.SpellContext.Target;
            Player SpellUser = Preview.SpellContext.SpellUser;
            AIMovementForecast SpellUserForecast = Preview.GetMovementForecastForAI(Map, SpellUser);
            Player.PlayerAbilities SpellUserAbilities = SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal SpellUserRollValue = SpellUserForecast.GetExpectedRollValue(SpellUserAbilities);
            if (TargetPlayer == SpellUser)
            {
                return SpellUserForecast.GetExpectedTransportValue(ListDestination) - SpellUserRollValue;
            }

            AIMovementForecast TargetForecast = Preview.GetMovementForecastForAI(Map, TargetPlayer);
            Player.PlayerAbilities TargetAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal RelocatedRollValue = 0;
            foreach (TerrainSorcererStreet LandingTerritory in ListDestination)
            {
                RelocatedRollValue += TargetForecast.GetExpectedRollValue(TargetAbilities, LandingTerritory.WorldPosition, DirectionNone);
            }

            TerrainSorcererStreet SpellUserTerritory = Map.GetTerrain(SpellUser.GamePiece.Position);
            decimal SpellUserLandingValue = SpellUserForecast.GetImmediateLandingValue(SpellUserTerritory);

            return SpellUserLandingValue - SpellUserRollValue + TargetForecast.GetExpectedRollValue(TargetAbilities) - RelocatedRollValue / ListDestination.Count;
        }

        public List<TerrainSorcererStreet> GetDestinations(SorcererStreetMap Map, Player TransportedPlayer)
        {
            List<TerrainSorcererStreet> ListDestination = new List<TerrainSorcererStreet>();
            if (_Destination == Destinations.Castle)
            {
                TerrainSorcererStreet Castle = CastleTerrain.FindStartingTerrain(Map);
                if (Castle != null)
                {
                    ListDestination.Add(Castle);
                }

                return ListDestination;
            }

            if (_Destination == Destinations.RandomLand)
            {
                foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
                {
                    foreach (TerrainSorcererStreet Territory in ActiveLayer.ArrayTerrain)
                    {
                        if (Territory.TerrainTypeIndex != 0 && Territory is ElementalTerrain)
                        {
                            ListDestination.Add(Territory);
                        }
                    }
                }

                return ListDestination;
            }

            TerrainSorcererStreet Origin = Map.GetTerrain(TransportedPlayer.GamePiece.Position);
            if (Origin == null)
            {
                return ListDestination;
            }

            Area StartingArea = null;
            if (_SearchWithinArea)
            {
                StartingArea = Map.GetTerrainArea(Origin);
            }

            List<SearchStep> ListCurrentStep = new List<SearchStep>();
            ListCurrentStep.Add(new SearchStep(Origin, DirectionNone));
            Dictionary<float, HashSet<TerrainSorcererStreet>> DicVisitedTerritoryByDirection = new Dictionary<float, HashSet<TerrainSorcererStreet>>();
            for (int D = 1; D <= MaximumSearchDistance && ListCurrentStep.Count != 0 && ListDestination.Count == 0; D++)
            {
                List<SearchStep> ListNextStep = new List<SearchStep>();
                foreach (SearchStep CurrentStep in ListCurrentStep)
                {
                    foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrainEntry in ActionPanelMovementPhase.GetNextTerrains(Map, CurrentStep.Territory.WorldPosition, CurrentStep.Direction, false))
                    {
                        TerrainSorcererStreet NextTerritory = NextTerrainEntry.Value;
                        float Direction = NextTerrainEntry.Key;
                        TerrainSorcererStreet LinkedTerritory = NextTerritory.GetTransportDestination(Map, 1, out float LinkedDirection);
                        if (LinkedTerritory != null)
                        {
                            NextTerritory = LinkedTerritory;
                            Direction = LinkedDirection;
                        }

                        if (StartingArea != null && !StartingArea.ListTerrainInArea.Contains(NextTerritory))
                        {
                            continue;
                        }

                        if (!DicVisitedTerritoryByDirection.TryGetValue(Direction, out HashSet<TerrainSorcererStreet> SetVisitedTerritory))
                        {
                            SetVisitedTerritory = new HashSet<TerrainSorcererStreet>();
                            DicVisitedTerritoryByDirection.Add(Direction, SetVisitedTerritory);
                        }

                        if (!SetVisitedTerritory.Add(NextTerritory))
                        {
                            continue;
                        }

                        ListNextStep.Add(new SearchStep(NextTerritory, Direction));
                        if (NextTerritory != Origin && IsEligibleDestination(Map, NextTerritory, TransportedPlayer) && !ListDestination.Contains(NextTerritory))
                        {
                            ListDestination.Add(NextTerritory);
                        }
                    }
                }

                ListCurrentStep = ListNextStep;
            }

            return ListDestination;
        }

        private bool IsEligibleDestination(SorcererStreetMap Map, TerrainSorcererStreet Terrain, Player TransportedPlayer)
        {
            string Type = Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex];
            switch (_Destination)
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
                    return Terrain is CastleTerrain || Terrain is TowerTerrain || Terrain is ShrineTerrain || Terrain is TempleTerrain || Terrain is FortuneTellerTerrain || Terrain is CardShopTerrain
                        || Terrain is SpellCircleTerrain || Terrain is SiegeTowerTerrain || Terrain is MagicTrapTerrain || Terrain is PathSwitchTerrain;

                case Destinations.Vacant:
                    return Terrain is ElementalTerrain && Terrain.PlayerOwner == null && Terrain.DefendingCreature == null;

                case Destinations.Checkpoint:
                    return Terrain is CastleTerrain || Terrain is TowerTerrain;

                case Destinations.OwnLand:
                    return Terrain.PlayerOwner == TransportedPlayer;

                default:
                    return false;
            }
        }

        public static void TransportPlayer(SorcererStreetMap Map, Player TransportedPlayer, TerrainSorcererStreet DestinationTerritory)
        {
            TransportedPlayer.GamePiece.SetPosition(Map.GetFinalPosition(DestinationTerritory.WorldPosition) + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
            TransportedPlayer.GamePiece.Direction = DirectionNone;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Player TransportedPlayer = LocalContext.SelfCreature.Owner;
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            if (SpellContext != null && !CanTransportOtherPlayer() && TransportedPlayer != SpellContext.SpellUser)
            {
                return null;
            }

            List<TerrainSorcererStreet> ListDestination = GetDestinations(Map, TransportedPlayer);
            if (ListDestination.Count == 0)
            {
                return null;
            }

            TerrainSorcererStreet DestinationTerritory = ListDestination[RandomHelper.Next(ListDestination.Count)];
            TransportPlayer(Map, TransportedPlayer, DestinationTerritory);
            if (_TravelAnimationPath.Length == 0)
            {
                if (ListDestination.Count > 1)
                {
                    SorcererStreetAudio.PlayWarp(Map);
                }
                else
                {
                    SorcererStreetAudio.PlayRouteChanged(Map);
                }
            }

            Map.SetPendingArrival(_TravelAnimationPath);
            return "Transported to " + DestinationTerritory.GridPosition;
        }

        protected override BaseEffect DoCopy()
        {
            TeleportPlayerEffect NewEffect = new TeleportPlayerEffect(Params);
            NewEffect._Destination = _Destination;
            NewEffect._SearchWithinArea = _SearchWithinArea;
            NewEffect._TravelAnimationPath = _TravelAnimationPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TeleportPlayerEffect SourceEffect = (TeleportPlayerEffect)Copy;
            _Destination = SourceEffect._Destination;
            _SearchWithinArea = SourceEffect._SearchWithinArea;
            _TravelAnimationPath = SourceEffect._TravelAnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("Where the player goes: the nearest vacant land, land of an element, special terrain or land they own, the castle, or any land picked at random.")]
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

        [Category("Effects")]
        [Description("Limits the nearest-land search to the player's current area.")]
        [DefaultValue(false)]
        public bool SearchWithinArea
        {
            get
            {
                return _SearchWithinArea;
            }
            set
            {
                _SearchWithinArea = value;
            }
        }

        [Category("Animation")]
        [Description("The travel animation played before the player lands. Leave empty to play the warp sound instead.")]
        [DefaultValue("")]
        public string TravelAnimationPath
        {
            get
            {
                return _TravelAnimationPath;
            }
            set
            {
                _TravelAnimationPath = value;
            }
        }

        #endregion
    }
}
