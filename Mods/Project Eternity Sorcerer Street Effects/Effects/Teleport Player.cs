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
        public static string Name = "Sorcerer Street Teleport Player";


        private Destinations _Destination;
        public enum Destinations { Vacant, Fire, Water, Earth, Air, Special, Castle }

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
            Player Target = Preview.SpellContext.Target;
            if (Destination != Destinations.Castle && Target != Preview.SpellContext.SpellUser)
            {
                return false;
            }

            Preview.ListTransportLanding = EligibleDestinations(Target);
            return true;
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
                    return Terrain is CastleTerrain || Terrain is TowerTerrain || Terrain is ShrineTerrain || Terrain is TempleTerrain || Type == TerrainSorcererStreet.FortuneTeller;

                case Destinations.Vacant:
                    return Terrain is ElementalTerrain && Terrain.PlayerOwner == null && Terrain.DefendingCreature == null;

                default:
                    return false;
            }
        }

        protected override string DoExecuteEffect()
        {
            SpellActivationContext SpellTargets = LocalContext.RequireSelection();
            Player TransportedPlayer = SpellTargets.Target;
            IReadOnlyList<TerrainSorcererStreet> ListDestination = EligibleDestinations(TransportedPlayer);
            if ((Destination != Destinations.Castle && TransportedPlayer != SpellTargets.SpellUser) || ListDestination.Count == 0)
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
            Params.QueueSpellUserLanding(SpellTargets.SpellUser);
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
