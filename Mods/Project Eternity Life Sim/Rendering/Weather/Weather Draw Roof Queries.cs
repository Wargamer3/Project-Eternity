using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class WeatherDraw
    {
        // Something over the place above the given floor keeps the rain off it.
        public static bool CeilingAbove(float WorldX, float WorldZ, int Floor)
        {
            float Top;
            bool RoofBox;
            return GetCover(WorldX, WorldZ, Floor, false, NoCover, out Top, out RoofBox);
        }

        static bool UnderRoof(float WorldX, float WorldZ)
        {
            return CeilingAbove(WorldX, WorldZ, 0);
        }

        // Where rain falling on the place stops. The roof map around the eye follows the real roof models and holds everything standing
        // there. Past it, the pieces' boxes answer, and Splashes is false where the top is a roof's box, which stands above its slopes.
        static bool GetLanding(float WorldX, float WorldZ, out float Top, out bool Splashes)
        {
            if (PrecipitationShelter.GetRoofTop(WorldX, WorldZ, out Top))
            {
                Splashes = true;
                return Top > NoCover;
            }

            bool RoofBox;
            bool Covered = GetCoverTop(WorldX, WorldZ, out Top, out RoofBox);
            Splashes = !RoofBox;
            return Covered;
        }

        // The highest surface over the place that stops the rain, from the pieces' collision.
        static bool GetCoverTop(float WorldX, float WorldZ, out float Top)
        {
            bool RoofBox;
            return GetCover(WorldX, WorldZ, 0, true, NoCover, out Top, out RoofBox);
        }

        // RoofBox tells that the top is the box around a roof model rather than its surface, which has too many triangles to look at for each drop:
        // the rain stops at the ridge's height all over the roof, and nothing should splash there.
        static bool GetCoverTop(float WorldX, float WorldZ, out float Top, out bool RoofBox)
        {
            return GetCover(WorldX, WorldZ, 0, true, NoCover, out Top, out RoofBox);
        }

        // Something covers the place higher than the given height, as a ceiling covers the walls of the room under it, or the place
        // is dug into the ground with rock over it.
        static bool CoveredAbove(float WorldX, float WorldZ, float Height)
        {
            if (IsUnderBuildingAt(WorldX, WorldZ, Height))
            {
                return true;
            }
            return RockCover.IsUnderRockAt(WorldX, WorldZ, Height);
        }

        // A floor or roof piece of a building stands higher than the given height over the place, as the ceiling of a room. Rock over a cave is left out.
        public static bool IsUnderBuildingAt(float WorldX, float WorldZ, float Height)
        {
            float Top;
            bool RoofBox;
            return GetCover(WorldX, WorldZ, 0, false, Height, out Top, out RoofBox);
        }

        // A floor or roof surface stands higher than the given height over the place, as a ceiling over the room under it.
        public static bool IsCoveredAbove(float WorldX, float WorldZ, float Height)
        {
            return CoveredAbove(WorldX, WorldZ, Height);
        }

        // The pieces the light baker counts as cover: floors, roofs and flimsy floors above the given floor.
        public static bool IsCover(BuildingItem Piece, int Floor)
        {
            if (Piece == null || Piece.Floor <= Floor)
            {
                return false;
            }

            return Piece.Kind == BuildingKind.Floor || Piece.Kind == BuildingKind.Roof || Piece.Kind == BuildingKind.FlimsyFloor;
        }

        // Looks through the loose pieces and every structure over the place, owned by a lot or wild. With Surface, Top is the
        // highest surface of the cover there. Without it, the first cover found that stands higher than the given height answers.
        static bool GetCover(float WorldX, float WorldZ, int Floor, bool Surface, float Height, out float Top, out bool RoofBox)
        {
            Top = NoCover;
            RoofBox = false;
            bool Hit = false;
            IList<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return false;
            }

            foreach (MapInfo Chunk in ListMaps)
            {
                if (Chunk == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                float LocalX = WorldX - Chunk.MapMapContainer.OffsetX;
                float LocalY = WorldZ - Chunk.MapMapContainer.OffsetY;
                if (LocalX < 0f || LocalY < 0f || LocalX >= Chunk.MapMapContainer.SpanX || LocalY >= Chunk.MapMapContainer.SpanY)
                {
                    continue;
                }

                ListCoverGroups.Clear();
                StructureWorld.Near(Chunk, LocalX, LocalY, LocalX, LocalY, ListCoverStructures, ListCoverGroups);
                foreach (PieceGroup ActiveGroup in ListCoverGroups)
                {
                    float PieceX = LocalX - ActiveGroup.Shift.X;
                    float PieceY = LocalY - ActiveGroup.Shift.Y;
                    foreach (BuildingItem CoverPiece in ActiveGroup.Buildings)
                    {
                        if (!IsCover(CoverPiece, Floor) || !CoverPiece.FootprintContains(PieceX, PieceY))
                        {
                            continue;
                        }

                        if (!Surface)
                        {
                            if (IsHigher(CoverPiece, PieceX, PieceY, Height))
                            {
                                return true;
                            }

                            continue;
                        }

                        float PieceTop;
                        if (GetPieceTop(CoverPiece, PieceX, PieceY, out PieceTop) && PieceTop > Top)
                        {
                            Top = PieceTop;
                            RoofBox = CoverPiece.Kind == BuildingKind.Roof;
                            Hit = true;
                        }
                    }
                }
            }

            return Hit;
        }

        // Whether the piece stands higher than that over the place. A roof goes down from its ridge to its eaves: someone who stands on it isn't under it.
        static bool IsHigher(BuildingItem Piece, float PieceX, float PieceY, float Height)
        {
            if (Height <= NoCover)
            {
                return true;
            }

            float Top;
            if (RoofShapes.IsRoof(Piece) && ModelFaces.HasRead(Piece.Model))
            {
                return Piece.Position.Z > Height || (RoofShapes.GetTop(Piece, PieceX, PieceY, out Top) && Top > Height);
            }

            return GetPieceTop(Piece, PieceX, PieceY, out Top) && Top > Height;
        }

        // Where a ray straight down through the place, in the piece's structure frame, first meets the piece.
        static bool GetPieceTop(BuildingItem Piece, float PieceX, float PieceY, out float Top)
        {
            float Start = Piece.Position.Z + Math.Max(Piece.Height, 8f) + 64f;
            float Best = Start - Piece.Position.Z + 64f;
            Top = NoCover;
            if (!ChunkSolidQuery.GetBuildingHit(Piece, new Ray(new Vector3(PieceX, Start, PieceY), Vector3.Down), ref Best))
            {
                return false;
            }

            Top = Start - Best;
            return true;
        }
    }
}
