using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelHubStep : ActionPanelDeathmatch
    {
        private const string PanelName = "ActionPanelHubStep";

        private int ActivePlayerIndex;
        private int ActiveSquadIndex;
        private Squad HubSquad;

        public ActionPanelHubStep(DeathmatchMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelHubStep(DeathmatchMap Map, int ActivePlayerIndex, int ActiveSquadIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveSquadIndex = ActiveSquadIndex;

            this.HubSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Map.CursorPosition = new Vector3(-1, -1, -1);

            Vector3 NextPosition = HubSquad.Position;
            float MovementX = Map.TileSize.X * 0.1f;
            float MovementY = Map.TileSize.Y * 0.1f;
            if (InputHelper.InputUpHold() && CheckTerrain(HubSquad.Position.X, HubSquad.Position.Y - MovementY))
            {
                NextPosition = new Vector3(HubSquad.Position.X, HubSquad.Position.Y - MovementY, HubSquad.Z);
            }
            if (InputHelper.InputDownHold() && CheckTerrain(HubSquad.Position.X, HubSquad.Position.Y + MovementY))
            {
                NextPosition = new Vector3(HubSquad.Position.X, HubSquad.Position.Y + MovementY, HubSquad.Z);
            }
            if (InputHelper.InputLeftHold() && CheckTerrain(HubSquad.Position.X - MovementX, HubSquad.Position.Y))
            {
                NextPosition = new Vector3(HubSquad.Position.X - MovementX, HubSquad.Position.Y, HubSquad.Z);
            }
            if (InputHelper.InputRightHold() && CheckTerrain(HubSquad.Position.X + MovementX, HubSquad.Position.Y))
            {
                NextPosition = new Vector3(HubSquad.Position.X + MovementX, HubSquad.Position.Y, HubSquad.Z);
            }

            if (NextPosition != HubSquad.Position)
            {
                Squad CollidingSquad = CheckHubSquad(NextPosition);
                if (CollidingSquad == null)
                {
                    HubSquad.SetPosition(NextPosition);
                }
                else
                {
                    Map.CursorPosition = CollidingSquad.Position;
                    Map.CursorPositionVisible = Map.CursorPosition;
                    CollidingSquad.OnMenuSelect(this, ActivePlayerIndex, Map.ListActionMenuChoice);
                }
            }

            foreach (MapSwitchPoint ActiveSwitchPoint in Map.LayerManager[0].ListMapSwitchPoint)
            {
                if (CheckPositionOverlap(ActiveSwitchPoint.Position, GetCornerGridPosition(NextPosition)))
                {
                    ActionPanelMapSwitch.ChangeSquadBetweenMaps(Map, HubSquad, ActiveSwitchPoint);
                }
            }

            //Update the camera if needed.
            while (HubSquad.Position.X - Map.Camera2DPosition.X - 3 * Map.TileSize.X < 0 && Map.Camera2DPosition.X > 0)
            {
                Map.Camera2DPosition.X -= MovementX;
            }
            while (HubSquad.Position.X - Map.Camera2DPosition.X >= Map.ScreenSize.X * Map.TileSize.X / 2 && Map.Camera2DPosition.X + Map.ScreenSize.X * Map.TileSize.X < Map.MapSize.X * Map.TileSize.X)
            {
                Map.Camera2DPosition.X += MovementX;
            }

            if (HubSquad.Position.Y - Map.Camera2DPosition.Y - 3 * Map.TileSize.Y < 0 && Map.Camera2DPosition.Y > 0)
            {
                Map.Camera2DPosition.Y -= MovementY;
            }
            while (HubSquad.Position.Y - Map.Camera2DPosition.Y >= Map.ScreenSize.Y * Map.TileSize.Y / 2 && Map.Camera2DPosition.Y + Map.ScreenSize.Y * Map.TileSize.Y < Map.MapSize.Y * Map.TileSize.Y)
            {
                Map.Camera2DPosition.Y += MovementY;
            }
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActiveSquadIndex = BR.ReadInt32();
            HubSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(ActiveSquadIndex);
        }

        protected override ActionPanel Copy()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// The squad stands between tiles, so its place is not rounded.
        /// </summary>
        private Vector3 GetCornerGridPosition(Vector3 WorldPosition)
        {
            return Map.ConvertToGridDistance(WorldPosition) - new Vector3(0.5f, 0.5f, 0);
        }

        private Squad CheckHubSquad(Vector3 WorldPosition)
        {
            foreach (Squad ActiveSquad in Map.ListPlayer[Map.ActivePlayerIndex].ListSquad)
            {
                if (ActiveSquad == HubSquad)
                    continue;

                if (CheckPositionOverlap(GetCornerGridPosition(ActiveSquad.Position), GetCornerGridPosition(WorldPosition)))
                    return ActiveSquad;
            }

            return null;
        }

        private bool CheckPositionOverlap(Vector3 GridPosition1, Vector3 GridPosition2)
        {
            float FinalPos1XTrunc = (float)Math.Truncate(GridPosition1.X);
            float FinalPos1XRound = (float)Math.Round(GridPosition1.X);
            float FinalPos1YTrunc = (float)Math.Truncate(GridPosition1.Y);
            float FinalPos1YRound = (float)Math.Round(GridPosition1.Y);

            float FinalPos2XTrunc = (float)Math.Truncate(GridPosition2.X);
            float FinalPos2XRound = (float)Math.Round(GridPosition2.X);
            float FinalPos2YTrunc = (float)Math.Truncate(GridPosition2.Y);
            float FinalPos2YRound = (float)Math.Round(GridPosition2.Y);

            if ((FinalPos1XTrunc == FinalPos2XTrunc || FinalPos1XTrunc == FinalPos2XRound || FinalPos1XRound == FinalPos2XTrunc || FinalPos1XRound == FinalPos2XRound)
                && (FinalPos1YTrunc == FinalPos2YTrunc || FinalPos1YTrunc == FinalPos2YRound || FinalPos1YRound == FinalPos2YTrunc || FinalPos1YRound == FinalPos2YRound))
                return true;

            return false;
        }

        private bool CheckTerrain(float WorldPositionX, float WorldPositionY)
        {
            Vector3 CornerGridPosition = GetCornerGridPosition(new Vector3(WorldPositionX, WorldPositionY, 0));
            float GridX = CornerGridPosition.X;
            float GridY = CornerGridPosition.Y;

            if (GridX < 0 || GridX > Map.MapSize.X - 1 || GridY < 0 || GridY > Map.MapSize.Y - 1)
                return false;

            float FinalPos1XTrunc = (float)Math.Truncate(GridX);
            float FinalPos1XRound = (float)Math.Round(GridX);
            float FinalPos1XCeil = (float)Math.Ceiling(GridX);
            float FinalPos1YTrunc = (float)Math.Truncate(GridY);
            float FinalPos1YRound = (float)Math.Round(GridY);
            float FinalPos1YCeil = (float)Math.Ceiling(GridY);

            List<Vector2> ListPosition = new List<Vector2>();
            ListPosition.Add(new Vector2(FinalPos1XTrunc, FinalPos1YTrunc));
            ListPosition.Add(new Vector2(FinalPos1XTrunc, FinalPos1YRound));
            ListPosition.Add(new Vector2(FinalPos1XTrunc, FinalPos1YCeil));

            ListPosition.Add(new Vector2(FinalPos1XRound, FinalPos1YTrunc));
            ListPosition.Add(new Vector2(FinalPos1XRound, FinalPos1YRound));
            ListPosition.Add(new Vector2(FinalPos1XRound, FinalPos1YCeil));

            ListPosition.Add(new Vector2(FinalPos1XCeil, FinalPos1YTrunc));
            ListPosition.Add(new Vector2(FinalPos1XCeil, FinalPos1YRound));
            ListPosition.Add(new Vector2(FinalPos1XCeil, FinalPos1YCeil));

            foreach (Vector2 ActivePosition in ListPosition)
            {
                Terrain ActiveTerrain = Map.GetTerrainAtGridPosition((int)ActivePosition.X, (int)ActivePosition.Y, 0);
                if (!Map.TerrainRestrictions.CanMove(HubSquad, HubSquad.CurrentLeader.UnitStat, ActiveTerrain.TerrainTypeIndex))
                    return false;
            }

            return true;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
