using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class LinkedTransportTerrain : TerrainSorcererStreet
    {
        private readonly string DepartureAnimation;
        private readonly string ArrivalAnimation;

        protected LinkedTransportTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex, string DepartureAnimation, string ArrivalAnimation)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
            this.DepartureAnimation = DepartureAnimation;
            this.ArrivalAnimation = ArrivalAnimation;
        }

        protected TerrainSorcererStreet GetLinkedTerrain(SorcererStreetMap Map)
        {
            foreach (TeleportPoint Link in Map.LayerManager.ListLayer[LayerIndex].ListTeleportPoint)
            {
                if (Link.Position.X != GridPosition.X || Link.Position.Y != GridPosition.Y)
                {
                    continue;
                }

                Point Destination = Link.OtherMapEntryPoint;
                int DestinationLayer = Link.OtherMapEntryLayer;
                if (DestinationLayer < 0 || DestinationLayer >= Map.LayerManager.ListLayer.Count
                    || Destination.X < 0 || Destination.X >= Map.MapSize.X || Destination.Y < 0 || Destination.Y >= Map.MapSize.Y)
                {
                    return null;
                }

                TerrainSorcererStreet LinkedTerrain = Map.LayerManager.ListLayer[DestinationLayer].ArrayTerrain[Destination.X, Destination.Y];
                if (LinkedTerrain != this && LinkedTerrain.TerrainTypeIndex != 0)
                {
                    return LinkedTerrain;
                }
                return null;
            }
            return null;
        }

        public override void PreloadContent(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            ListAnimationPath.Add(Map.WorldAnimations.GetAnimationPath(DepartureAnimation));
            if (ArrivalAnimation != null)
            {
                ListAnimationPath.Add(Map.WorldAnimations.GetAnimationPath(ArrivalAnimation));
            }
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            TerrainSorcererStreet Destination = GetTransportDestination(Map, MovementRemaining, out float Direction);
            if (Destination == null)
            {
                return;
            }

            Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            Vector3 DestinationPosition = Map.GetFinalPosition(Destination.WorldPosition) + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
            if (ArrivalAnimation != null)
            {
                SorcererStreetAudio.PlayWarp(Map);
            }

            if (Map.Content != null && !Map.IsServer && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                ActionPanelSorcererStreet Transport = new ActionPanelTransportAnimation(Map, ActivePlayerIndex, DestinationPosition, Direction, DepartureAnimation, ArrivalAnimation);
                if (ArrivalAnimation != null)
                {
                    Transport = new ActionPanelSystemMessage(Map, ActivePlayerIndex, "Warp", Transport);
                }

                Map.ListActionMenuChoice.AddToPanelListAndSelect(Transport);
                return;
            }

            ActivePlayer.GamePiece.Direction = Direction;
            ActivePlayer.GamePiece.SetPosition(DestinationPosition);
        }
    }

    public sealed class WarpCircleTerrain : LinkedTransportTerrain
    {
        private readonly bool WarpWhilePassing;

        public WarpCircleTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex, bool WarpWhilePassing)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex, "Sorcerer Street/Warp Departure", "Sorcerer Street/Warp Arrival")
        {
            this.WarpWhilePassing = WarpWhilePassing;
        }

        public override TerrainSorcererStreet GetTransportDestination(SorcererStreetMap Map, int MovementRemaining, out float Direction)
        {
            Direction = DirectionNone;
            if (MovementRemaining > 0 && !WarpWhilePassing)
            {
                return null;
            }

            TerrainSorcererStreet Destination = GetLinkedTerrain(Map);
            if (Destination == null)
            {
                return null;
            }

            Dictionary<float, TerrainSorcererStreet> DicExit = ActionPanelMovementPhase.GetNextTerrains(Map, Destination.WorldPosition, DirectionNone, false);
            if (DicExit.Count == 1)
            {
                foreach (float ExitDirection in DicExit.Keys)
                {
                    Direction = ExitDirection;
                }
            }
            return Destination;
        }

    }

    public sealed class BridgeTerrain : LinkedTransportTerrain
    {
        public BridgeTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex, "Sorcerer Street/Bridge Crossing", null)
        {
        }

        public override TerrainSorcererStreet GetTransportDestination(SorcererStreetMap Map, int MovementRemaining, out float Direction)
        {
            Direction = DirectionNone;
            TerrainSorcererStreet Destination = GetLinkedTerrain(Map);
            if (Destination == null)
            {
                return null;
            }

            if (Destination.GridPosition.X > GridPosition.X)
            {
                Direction = DirectionRight;
            }
            else if (Destination.GridPosition.X < GridPosition.X)
            {
                Direction = DirectionLeft;
            }
            else if (Destination.GridPosition.Y > GridPosition.Y)
            {
                Direction = DirectionDown;
            }
            else if (Destination.GridPosition.Y < GridPosition.Y)
            {
                Direction = DirectionUp;
            }

            //The other bridge is behind the piece, not the square next to it, so that square stays open.
            float DirectionBack = (Direction + 180) % 360;
            if (ActionPanelMovementPhase.GetNextTerrains(Map, Destination.WorldPosition, DirectionNone, false).ContainsKey(DirectionBack))
            {
                Direction = DirectionNone;
            }

            return Destination;
        }
    }
}
