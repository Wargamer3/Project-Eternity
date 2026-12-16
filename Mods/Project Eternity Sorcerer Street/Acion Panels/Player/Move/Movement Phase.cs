using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMovementPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "MovePlayer";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private int Movement;
        private bool Backward;
        private float TravelDirection;
        private float RotationValue;
        private TerrainSorcererStreet NextTerrain;
        private bool WaitingForTerrainTransport;
        private bool WaitingForTransportArrival;
        private ActionPanelChooseDirection DirectionPicker;

        public ActionPanelMovementPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMovementPhase(SorcererStreetMap Map, int ActivePlayerIndex, int Movement, bool Backward)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.Movement = Movement;
            this.Backward = Backward;
        }

        public override void OnSelect()
        {
            Map.PlayerMovements.StartPlayerWalk(ActivePlayer);
            TravelDirection = ActivePlayer.GamePiece.Direction;
            if (Backward && TravelDirection != DirectionNone)
            {
                TravelDirection = (TravelDirection + 180) % 360;
                SorcererStreetAudio.PlayRouteChanged(Map);
            }
            PrepareToMoveToNextTerrain(ActivePlayer.GamePiece.Position, TravelDirection == DirectionNone);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            RotationValue += (float)gameTime.ElapsedGameTime.TotalSeconds;

            ContinueMovement();
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            RotationValue += (float)gameTime.ElapsedGameTime.TotalSeconds;
            ContinueMovement();
        }

        private void ContinueMovement()
        {
            if (WaitingForTransportArrival)
            {
                if (Map.ActiveTransportAnimation == null)
                {
                    WaitingForTransportArrival = false;
                    ContinueAfterTerrainArrival(true);
                }
                return;
            }

            if (WaitingForTerrainTransport)
            {
                if (Map.MovementAnimation.Count == 0)
                {
                    WaitingForTerrainTransport = false;
                    ReachTerrain();
                }
                return;
            }

            if (DirectionPicker != null && DirectionPicker.ChosenTerrain != null)
            {
                NextTerrain = DirectionPicker.ChosenTerrain;
                DirectionPicker = null;
                TravelDirection = ActivePlayer.GamePiece.Direction;
                MoveToNextTerrain();
            }
            else if (DirectionPicker == null && Map.MovementAnimation.Count == 0)
            {
                PrepareToMoveToNextTerrain(ActivePlayer.GamePiece.Position, true);
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActivePlayer.GamePiece.Direction = BR.ReadFloat();
            TravelDirection = ActivePlayer.GamePiece.Direction;
            ActivePlayer.GamePiece.SetPosition(new Vector3(BR.ReadFloat(), BR.ReadFloat(), BR.ReadFloat()));
            NextTerrain = Map.ReadTerritory(BR);
            Movement = BR.ReadInt32();
        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            ByteReader BR = new ByteReader(ArrayUpdateData);
            ActivePlayer.GamePiece.Direction = BR.ReadFloat();
            TravelDirection = ActivePlayer.GamePiece.Direction;
            ActivePlayer.GamePiece.SetPosition(new Vector3(BR.ReadFloat(), BR.ReadFloat(), BR.ReadFloat()));
            NextTerrain = Map.ReadTerritory(BR);
            Movement = BR.ReadInt32();
            BR.Clear();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendFloat(ActivePlayer.GamePiece.Direction);
            BW.AppendFloat(ActivePlayer.GamePiece.Position.X);
            BW.AppendFloat(ActivePlayer.GamePiece.Position.Y);
            BW.AppendFloat(ActivePlayer.GamePiece.Position.Z);
            // Without a next land, the copy reads the land the piece stands on, as it did from the piece position.
            if (NextTerrain == null)
            {
                Map.WriteTerritory(BW, Map.GetTerrain(ActivePlayer.GamePiece.Position));
            }
            else
            {
                Map.WriteTerritory(BW, NextTerrain);
            }
            BW.AppendInt32(Movement);
        }

        public override byte[] DoWriteUpdate()
        {
            ByteWriter BW = new ByteWriter();

            BW.AppendFloat(ActivePlayer.GamePiece.Direction);
            BW.AppendFloat(ActivePlayer.GamePiece.Position.X);
            BW.AppendFloat(ActivePlayer.GamePiece.Position.Y);
            BW.AppendFloat(ActivePlayer.GamePiece.Position.Z);
            // Without a next land, the copy reads the land the piece stands on, as it did from the piece position.
            if (NextTerrain == null)
            {
                Map.WriteTerritory(BW, Map.GetTerrain(ActivePlayer.GamePiece.Position));
            }
            else
            {
                Map.WriteTerritory(BW, NextTerrain);
            }
            BW.AppendInt32(Movement);

            byte[] ArrayUpdateData = BW.GetBytes();
            BW.ClearWriteBuffer();

            return ArrayUpdateData;
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMovementPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawDiceHolder(g, new Vector2(Constants.Width / 8, Constants.Height / 4), Movement);
        }

        private void MoveToNextTerrain()
        {
            ActivePlayer.GamePiece.Direction = TravelDirection;
            if (Backward && TravelDirection != DirectionNone)
            {
                ActivePlayer.GamePiece.Direction = (TravelDirection + 180) % 360;
            }

            Vector3 FinalPosition = NextTerrain.WorldPosition;
            FinalPosition = Map.GetFinalPosition(FinalPosition);
            Map.MovementAnimation.Add(ActivePlayer.GamePiece, ActivePlayer.GamePiece.Position, FinalPosition);
            ActivePlayer.GamePiece.SetPosition(FinalPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
            if (NextTerrain.PlayerOwner == ActivePlayer)
            {
                Map.ListPassedTerrain.Add(NextTerrain);
                Map.ListHighlightedTerrain.Add(NextTerrain);
            }

            if (Map.ActivateCreatureWalkedOver(NextTerrain, ActivePlayer))
            {
                Movement = 0;
            }

            if (HasForcedStop(NextTerrain))
            {
                Movement = 0;
                if (NextTerrain.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ForceStopOnce)
                {
                    NextTerrain.DefendingCreature.Enchant = null;
                    NextTerrain.DefendingCreature.ClearAbilities();
                }
            }

            --Movement;
            TerrainSorcererStreet TransportDestination = NextTerrain.GetTransportDestination(Map, Movement, out _);
            if (Movement > 0 && TransportDestination == null && GetNextTerrains(Map, ActivePlayer.GamePiece.Position, TravelDirection, false).Count == 0)
            {
                Movement = 0;
                TransportDestination = NextTerrain.GetTransportDestination(Map, Movement, out _);
            }

            if (TransportDestination != null)
            {
                WaitingForTerrainTransport = true;
                return;
            }

            ReachTerrain();
        }

        private void ReachTerrain()
        {
            Vector3 ArrivalPosition = ActivePlayer.GamePiece.Position;
            NextTerrain.OnReached(Map, ActivePlayerIndex, Movement);
            if (Map.ActiveTransportAnimation != null)
            {
                WaitingForTransportArrival = true;
                return;
            }

            ContinueAfterTerrainArrival(ActivePlayer.GamePiece.Position != ArrivalPosition);
        }

        private void ContinueAfterTerrainArrival(bool ChangedPosition)
        {
            if (ChangedPosition)
            {
                TravelDirection = ActivePlayer.GamePiece.Direction;
                if (Movement > 0 && GetNextTerrains(Map, ActivePlayer.GamePiece.Position, TravelDirection, false).Count == 0)
                {
                    Movement = 0;
                }
            }

            if (Movement <= 0 && ListActionMenuChoice.HasMainPanel)
            {
                RemoveFromPanelList(this);

                // A transport that closes the move leaves the player on the destination with the territory commands.
                if (ChangedPosition)
                {
                    AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
                }

                UpdatePlayerStoppedEvent();
            }

            if (Map.OnlineClient != null)
            {
                Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
            }
        }

        private void PrepareToMoveToNextTerrain(Vector3 PlayerPosition, bool AllowDirectionChange)
        {
            if (Movement <= 0)
            {
                NextTerrain = Map.GetTerrain(PlayerPosition);
                MoveToNextTerrain();
                return;
            }

            Dictionary<float, TerrainSorcererStreet> DicNextTerrain = GetNextTerrains(Map, PlayerPosition, TravelDirection, false);

            if (DicNextTerrain.Count == 0)
            {
                RemoveFromPanelList(this);
                Map.GetTerrain(PlayerPosition).OnReached(Map, ActivePlayerIndex, 0);
                UpdatePlayerStoppedEvent();
                return;
            }

            if (DicNextTerrain.Count > 1 && AllowDirectionChange)
            {
                NextTerrain = null;
                DirectionPicker = new ActionPanelChooseDirection(Map, ActivePlayerIndex, Movement, DicNextTerrain);
                AddToPanelListAndSelect(DirectionPicker);
                return;
            }

            if (!DicNextTerrain.TryGetValue(TravelDirection, out NextTerrain))
            {
                foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrainEntry in DicNextTerrain)
                {
                    TravelDirection = NextTerrainEntry.Key;
                    NextTerrain = NextTerrainEntry.Value;
                    break;
                }
            }

            MoveToNextTerrain();
        }

        // Runs after the terrain opened its commands, so a dialogue the map scripts open shows before them.
        private void UpdatePlayerStoppedEvent()
        {
            if (!Map.Alive)
            {
                return;
            }

            TerrainSorcererStreet StopTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            List<int> ListStopOutput = new List<int>();
            if (TowerTerrain.TryGetCheckpoint(Map.TerrainHolder.ListTerrainType[StopTerrain.TerrainTypeIndex], out _))
            {
                ListStopOutput.Add(SorcererStreetMap.StoppedOnFortOutput);
            }
            else if (ActivePlayer.ListPassedCheckpoint.Count > 0)
            {
                ListStopOutput.Add(SorcererStreetMap.StoppedHasPassedFortOutput);
            }

            if (StopTerrain is ElementalTerrain && StopTerrain.TerrainTypeIndex != 0)
            {
                bool OwnLand = StopTerrain.DefendingCreature != null && StopTerrain.PlayerOwner.TeamIndex == ActivePlayer.TeamIndex;
                if (OwnLand)
                {
                    ListStopOutput.Add(SorcererStreetMap.StoppedOnOwnLandOutput);
                }

                if (HasPassedOtherOwnLand(StopTerrain))
                {
                    ListStopOutput.Add(SorcererStreetMap.StoppedPassedOwnLandOutput);
                }

                if (StopTerrain.DefendingCreature == null)
                {
                    ListStopOutput.Add(SorcererStreetMap.StoppedOnVacantLandOutput);
                }
                else if (!OwnLand)
                {
                    ListStopOutput.Add(SorcererStreetMap.StoppedOnEnemyLandOutput);
                }
            }

            Map.UpdateMapEventUntilPanelOpens(SorcererStreetMap.EventTypePlayerStopped, ListStopOutput);
        }

        private bool HasPassedOtherOwnLand(TerrainSorcererStreet StopTerrain)
        {
            foreach (TerrainSorcererStreet PassedTerrain in Map.ListPassedTerrain)
            {
                if (PassedTerrain != StopTerrain)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool HasForcedStop(TerrainSorcererStreet Terrain)
        {
            return Terrain.DefendingCreature != null && Terrain.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ForceStop;
        }

        public static Dictionary<float, TerrainSorcererStreet> GetNextTerrains(SorcererStreetMap Map, Vector3 CurrentPosition, float PlayerDirection, bool Backward)
        {
            if (Backward && PlayerDirection != DirectionNone)
            {
                PlayerDirection = (PlayerDirection + 180) % 360;
            }
            Dictionary<float, TerrainSorcererStreet> DicNextTerrain = new Dictionary<float, TerrainSorcererStreet>();

            if (Map.IsInsideMap(new Vector3(CurrentPosition.X, CurrentPosition.Y - Map.TileSize.Y, CurrentPosition.Z)))
            {
                DicNextTerrain.Add(DirectionUp, Map.GetTerrain(new Vector3(CurrentPosition.X, CurrentPosition.Y - Map.TileSize.Y, CurrentPosition.Z)));
            }
            if (Map.IsInsideMap(new Vector3(CurrentPosition.X, CurrentPosition.Y + Map.TileSize.Y, CurrentPosition.Z)))
            {
                DicNextTerrain.Add(DirectionDown, Map.GetTerrain(new Vector3(CurrentPosition.X, CurrentPosition.Y + Map.TileSize.Y, CurrentPosition.Z)));
            }
            if (Map.IsInsideMap(new Vector3(CurrentPosition.X - Map.TileSize.X, CurrentPosition.Y, CurrentPosition.Z)))
            {
                DicNextTerrain.Add(DirectionLeft, Map.GetTerrain(new Vector3(CurrentPosition.X - Map.TileSize.X, CurrentPosition.Y, CurrentPosition.Z)));
            }
            if (Map.IsInsideMap(new Vector3(CurrentPosition.X + Map.TileSize.X, CurrentPosition.Y, CurrentPosition.Z)))
            {
                DicNextTerrain.Add(DirectionRight, Map.GetTerrain(new Vector3(CurrentPosition.X + Map.TileSize.X, CurrentPosition.Y, CurrentPosition.Z)));
            }

            List<float> ListDirection = new List<float>(DicNextTerrain.Keys);
            foreach (float ActiveDirection in ListDirection)
            {
                if (PlayerDirection == DirectionLeft && ActiveDirection == DirectionRight)
                {
                    DicNextTerrain.Remove(ActiveDirection);
                }
                else if (PlayerDirection == DirectionRight && ActiveDirection == DirectionLeft)
                {
                    DicNextTerrain.Remove(ActiveDirection);
                }
                else if (PlayerDirection == DirectionUp && ActiveDirection == DirectionDown)
                {
                    DicNextTerrain.Remove(ActiveDirection);
                }
                else if (PlayerDirection == DirectionDown && ActiveDirection == DirectionUp)
                {
                    DicNextTerrain.Remove(ActiveDirection);
                }
                else if (DicNextTerrain[ActiveDirection].TerrainTypeIndex == 0)
                {
                    DicNextTerrain.Remove(ActiveDirection);
                }
            }

            return DicNextTerrain;
        }
    }
}
