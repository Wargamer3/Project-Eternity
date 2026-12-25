using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BoardPlatform
    {
        public readonly BattleMapPlatform Platform;
        public readonly SorcererStreetMap PlatformMap;
        private Matrix PieceWorld;
        private bool HasPieceWorld;

        public BoardPlatform(BattleMapPlatform Platform, SorcererStreetMap PlatformMap)
        {
            this.Platform = Platform;
            this.PlatformMap = PlatformMap;
            PieceWorld = Matrix.Identity;
            HasPieceWorld = false;
        }

        public TerrainSorcererStreet GetSquare(Vector3 WorldPosition)
        {
            TerrainSorcererStreet PlatformSquare = PlatformMap.GetTerrain(Platform.ConvertToLocalCellCenter(WorldPosition));
            if (PlatformSquare == null || PlatformSquare.TerrainTypeIndex == 0)
            {
                return null;
            }

            return PlatformSquare;
        }

        public Vector3 GetFinalPosition(Vector3 WorldPosition, TerrainSorcererStreet PlatformSquare)
        {
            Vector3 LocalPosition = Platform.ConvertToLocalPosition(WorldPosition);
            Vector2 PositionInTile = new Vector2(LocalPosition.X - PlatformSquare.GridPosition.X * PlatformMap.TileSize.X, LocalPosition.Y - PlatformSquare.GridPosition.Y * PlatformMap.TileSize.Y);
            DrawableTile SquareTile = PlatformMap.LayerManager.ListLayer[PlatformSquare.LayerIndex].ArrayTile[PlatformSquare.GridPosition.X, PlatformSquare.GridPosition.Y];

            return WorldPosition + new Vector3(0, 0, SquareTile.Terrain3DInfo.GetZOffset(PositionInTile, PlatformSquare.Height));
        }

        public void MovePieces(List<Player> ListBoardPlayer)
        {
            Matrix PlatformWorld = PlatformMap.World;
            if (!HasPieceWorld)
            {
                PieceWorld = PlatformWorld;
                HasPieceWorld = true;
                return;
            }

            if (PlatformWorld == PieceWorld)
            {
                return;
            }

            Matrix PreviousWorldInverse = Matrix.Invert(PieceWorld);
            Matrix PieceMovement = PreviousWorldInverse * PlatformWorld;

            foreach (Player BoardPlayer in ListBoardPlayer)
            {
                if (BoardPlayer.GamePiece == null)
                {
                    continue;
                }

                Vector3 PreviousLocalPosition = TransformBoardPosition(BoardPlayer.GamePiece.Position, PreviousWorldInverse);
                if (HasSquareAtLocalPosition(PreviousLocalPosition))
                {
                    BoardPlayer.GamePiece.SetPosition(TransformBoardPosition(BoardPlayer.GamePiece.Position, PieceMovement));
                }
            }

            foreach (MapLayer PlatformLayer in PlatformMap.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet PlatformSquare in PlatformLayer.ArrayTerrain)
                {
                    if (PlatformSquare.DefendingCreature != null)
                    {
                        PlatformSquare.DefendingCreature.GamePiece.SetPosition(TransformBoardPosition(PlatformSquare.DefendingCreature.GamePiece.Position, PieceMovement));
                    }
                }
            }

            PieceWorld = PlatformWorld;
        }

        public bool HasSquareUnder(Vector3 BoardPosition)
        {
            return HasSquareAtLocalPosition(TransformBoardPosition(BoardPosition, Matrix.Invert(PieceWorld)));
        }

        /// <summary>
        /// The board replaces its camera after loading its platforms and overrides it during spells, rotations, and map viewing, so the platform takes the current one every time it is drawn.
        /// </summary>
        public void Draw(CustomSpriteBatch g, Camera3D BoardCamera, Camera3D BoardCameraOverride)
        {
            PlatformMap.Camera3D = BoardCamera;
            PlatformMap.Camera3DOverride = BoardCameraOverride;
            PlatformMap.LayerManager.Draw(g);
        }

        public Vector3 GetPivot()
        {
            Vector3 LocalCenter = new Vector3(PlatformMap.MapSize.X * PlatformMap.TileSize.X / 2f, 0, PlatformMap.MapSize.Y * PlatformMap.TileSize.Y / 2f);

            return Vector3.Transform(LocalCenter, PlatformMap.World);
        }

        private bool HasSquareAtLocalPosition(Vector3 LocalPosition)
        {
            TerrainSorcererStreet PlatformSquare = PlatformMap.GetTerrain(LocalPosition);

            return PlatformSquare != null && PlatformSquare.TerrainTypeIndex > 0;
        }

        private static Vector3 TransformBoardPosition(Vector3 BoardPosition, Matrix Transform)
        {
            Vector3 RenderPosition = Vector3.Transform(new Vector3(BoardPosition.X, BoardPosition.Z, BoardPosition.Y), Transform);

            return new Vector3(RenderPosition.X, RenderPosition.Z, RenderPosition.Y);
        }
    }
}
