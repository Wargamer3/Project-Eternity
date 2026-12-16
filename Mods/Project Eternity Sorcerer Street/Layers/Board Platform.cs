using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A platform map placed on the board, such as a part that turns.
    /// Its squares join the board through their world position, and the pieces standing on them move with it.
    /// </summary>
    public class BoardPlatform
    {
        public readonly BattleMapPlatform Platform;
        public readonly SorcererStreetMap PlatformMap;
        private Matrix PieceWorld;//World the pieces standing on the platform were last placed for.
        private bool HasPieceWorld;

        public BoardPlatform(BattleMapPlatform Platform, SorcererStreetMap PlatformMap)
        {
            this.Platform = Platform;
            this.PlatformMap = PlatformMap;
            PieceWorld = Matrix.Identity;
            HasPieceWorld = false;
        }

        /// <summary>The platform's square in the board cell that holds the position, or null when the platform has no square there.</summary>
        public TerrainSorcererStreet GetSquare(Vector3 WorldPosition)
        {
            TerrainSorcererStreet PlatformSquare = PlatformMap.GetTerrain(Platform.ConvertToLocalCellCenter(WorldPosition));
            if (PlatformSquare == null || PlatformSquare.TerrainTypeIndex == 0)
            {
                return null;
            }

            return PlatformSquare;
        }

        /// <summary>Adds the height of the platform square's surface under the position, as SorcererStreetMap.GetFinalPosition does for the board's own squares.</summary>
        public Vector3 GetFinalPosition(Vector3 WorldPosition, TerrainSorcererStreet PlatformSquare)
        {
            Vector3 LocalPosition = Platform.ConvertToLocalPosition(WorldPosition);
            Vector2 PositionInTile = new Vector2(LocalPosition.X - PlatformSquare.GridPosition.X * PlatformMap.TileSize.X, LocalPosition.Y - PlatformSquare.GridPosition.Y * PlatformMap.TileSize.Y);
            DrawableTile SquareTile = PlatformMap.LayerManager.ListLayer[PlatformSquare.LayerIndex].ArrayTile[PlatformSquare.GridPosition.X, PlatformSquare.GridPosition.Y];

            return WorldPosition + new Vector3(0, 0, SquareTile.Terrain3DInfo.GetZOffset(PositionInTile, PlatformSquare.Height));
        }

        /// <summary>
        /// Moves the players and creatures standing on the platform by the change of its world since the last call.
        /// The first call only records the world, since the spawner places the platform before the game starts.
        /// </summary>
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

        /// <summary>Whether a piece at the board position stands on one of the platform's squares, where the pieces were last placed.</summary>
        public bool HasSquareUnder(Vector3 BoardPosition)
        {
            return HasSquareAtLocalPosition(TransformBoardPosition(BoardPosition, Matrix.Invert(PieceWorld)));
        }

        /// <summary>The point the platform turns around, the center of its map, in render axes.</summary>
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

        /// <summary>Board positions keep the grid plane in X and Y with Z up, while the world matrix works in render axes with Y up.</summary>
        private static Vector3 TransformBoardPosition(Vector3 BoardPosition, Matrix Transform)
        {
            Vector3 RenderPosition = Vector3.Transform(new Vector3(BoardPosition.X, BoardPosition.Z, BoardPosition.Y), Transform);

            return new Vector3(RenderPosition.X, RenderPosition.Z, RenderPosition.Y);
        }
    }
}
