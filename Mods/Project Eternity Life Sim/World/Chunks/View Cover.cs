using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What of a building hides a character from a view behind it: the roofs and the floors. The walls between them aren't drawn (PlacedBoxDraw).
    public static class ViewCover
    {
        // Shortens Distance to where the ray, in the space of the camera, first meets a roof or a floor near the chunk. Its direction is of unit length.
        public static bool GetHit(MapInfo Chunk, Ray ViewRay, ref float Distance, out Vector3 Normal)
        {
            Normal = Vector3.Zero;
            if (Chunk == null)
            {
                return false;
            }

            Vector3 Start = ViewRay.Position - ChunkOrigin.Shift(Chunk);
            Vector3 End = Start + ViewRay.Direction * Distance;
            List<PieceGroup> ListGroup = new List<PieceGroup>();
            StructureWorld.Near(Chunk, Math.Min(Start.X, End.X), Math.Min(Start.Z, End.Z), Math.Max(Start.X, End.X), Math.Max(Start.Z, End.Z), new List<Structure>(), ListGroup);
            bool HasHit = false;
            foreach (PieceGroup NearGroup in ListGroup)
            {
                Ray Local = new Ray(Start - new Vector3(NearGroup.Shift.X, NearGroup.Shift.Z, NearGroup.Shift.Y), ViewRay.Direction);
                foreach (BuildingItem NearBuilding in NearGroup.Buildings)
                {
                    Vector3 PieceNormal;
                    if (IsCover(NearBuilding) && NearBuilding.SolidReach.IsNear(Local, Distance) && GetPieceHit(NearBuilding, Local, ref Distance, out PieceNormal))
                    {
                        Normal = PieceNormal;
                        HasHit = true;
                    }
                }
            }

            return HasHit;
        }

        private static bool IsCover(BuildingItem Piece)
        {
            return Piece != null && (Piece.Kind == BuildingKind.Roof || Piece.Kind == BuildingKind.Floor || Piece.Kind == BuildingKind.FlimsyFloor);
        }

        private static bool GetPieceHit(BuildingItem Piece, Ray Local, ref float Distance, out Vector3 Normal)
        {
            if (!RoofShapes.IsRoof(Piece))
            {
                return ChunkSolidQuery.GetBuildingHit(Piece, Local, ref Distance, out Normal);
            }

            // Its model is read in the background: until then the view goes through it.
            Normal = Vector3.Zero;
            return ModelFaces.HasRead(Piece.Model) && RoofShapes.GetHit(Piece, Local, ref Distance, out Normal);
        }
    }
}
