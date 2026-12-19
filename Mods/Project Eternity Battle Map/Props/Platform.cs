using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.AI;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public class BattleMapPlatform
    {
        private BattleMap PlatformMap;
        public BattleMap Map => PlatformMap;

        public AIContainer PlatformAI;
        public Vector3 Position;
        public float Yaw;
        public float Pitch;
        public float Roll;
        private float OffsetX;
        private float OffsetY;

        public void SetMap(BattleMap Map, BattleMap Parent)
        {
            this.PlatformMap = Map;
            Map.IsAPlatform = true;
            Map.Camera3D = Parent.Camera3D;

            OffsetX = PlatformMap.MapSize.X * PlatformMap.TileSize.X / 2;
            OffsetY = PlatformMap.MapSize.Y * PlatformMap.TileSize.Y / 2;
        }

        public void UpdateWorld()
        {
            Matrix ToOrigin = Matrix.CreateTranslation(-new Vector3(OffsetX, 0, OffsetY));

            Matrix YawMatrix = Matrix.CreateRotationY(Yaw);
            Matrix PitchMatrix = Matrix.CreateRotationX(Pitch);
            Matrix RollMatrix = Matrix.CreateRotationZ(Roll);

            Matrix ToFinalPosition = Matrix.CreateTranslation(new Vector3(Position.X + OffsetX - PlatformMap.TileSize.X / 2, Position.Y, Position.Z + OffsetY - PlatformMap.TileSize.Y / 2));

            PlatformMap.SetWorld(ToOrigin * YawMatrix * PitchMatrix * RollMatrix * ToFinalPosition);
        }

        /// <summary>
        /// Converts a position of the parent map (X, Y on the grid plane, Z up) into the platform map's own space.
        /// </summary>
        public Vector3 ConvertToLocalPosition(Vector3 WorldPosition)
        {
            Vector3 LocalPosition3D = Vector3.Transform(new Vector3(WorldPosition.X, WorldPosition.Z, WorldPosition.Y), Matrix.Invert(PlatformMap.World));

            return new Vector3(LocalPosition3D.X, LocalPosition3D.Z, LocalPosition3D.Y);
        }

        /// <summary>
        /// Center of the parent map's cell that holds the position, in the platform map's own space.
        /// The center stays inside the same cell after a quarter turn, where a cell corner would land on a neighbor's edge.
        /// </summary>
        public Vector3 ConvertToLocalCellCenter(Vector3 WorldPosition)
        {
            float CellCenterX = (float)Math.Floor(WorldPosition.X / PlatformMap.TileSize.X) * PlatformMap.TileSize.X + PlatformMap.TileSize.X / 2f;
            float CellCenterY = (float)Math.Floor(WorldPosition.Y / PlatformMap.TileSize.Y) * PlatformMap.TileSize.Y + PlatformMap.TileSize.Y / 2f;

            return ConvertToLocalPosition(new Vector3(CellCenterX, CellCenterY, WorldPosition.Z));
        }

        public void AddLocalPlayer(BattleMapPlayer ActivePlayer)
        {
            PlatformMap.AddLocalPlayer(ActivePlayer);
        }

        public void Update(GameTime gameTime)
        {
            PlatformMap.Update(gameTime);
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
            PlatformMap.BeginDraw(g);
        }

        public void Draw(CustomSpriteBatch g)
        {
            PlatformMap.Draw(g);
        }
    }
}
