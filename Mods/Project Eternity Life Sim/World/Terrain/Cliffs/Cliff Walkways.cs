using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pieces people walk on over a bank, such as a bridge.
    internal static class CliffWalkways
    {
        internal static List<BoundingBox> Get(WorldSlot Slot, Vector2 Low, Vector2 High)
        {
            List<BoundingBox> ListWalkway = new List<BoundingBox>();
            if (Slot != WorldStream.Slot || WorldStream.Structures == null)
            {
                return ListWalkway;
            }

            List<Structure> ListNear = new List<Structure>();
            WorldStream.Structures.Overlapping(Low.X, Low.Y, High.X, High.Y, ListNear);
            foreach (Structure Near in ListNear)
            {
                foreach (BuildingItem Piece in Near.Buildings)
                {
                    SurfaceItem Shape = WallCatalog.FittedModel(Piece.Model);
                    if (Shape != null && (Shape.WalkMesh != null || Shape.SolidMesh != null))
                    {
                        ListWalkway.Add(GetBox(Near, Piece));
                    }
                }
            }

            return ListWalkway;
        }

        private static BoundingBox GetBox(Structure Owner, BuildingItem Piece)
        {
            float Cosine = MathF.Abs(MathF.Cos(Piece.Angle));
            float Sine = MathF.Abs(MathF.Sin(Piece.Angle));
            Vector3 Half = new Vector3(Cosine * Piece.Width + Sine * Piece.Length, Piece.Height * 2f, Sine * Piece.Width + Cosine * Piece.Length) * 0.5f;
            Vector3 Middle = new Vector3(Convert.ToSingle(Owner.OriginX) + Piece.Position.X, Piece.Position.Z, Convert.ToSingle(Owner.OriginY) + Piece.Position.Y);
            return new BoundingBox(Middle - Half, Middle + Half);
        }
    }
}
