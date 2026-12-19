using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A fingerprint of what a structure is made of: each piece's place, size, kind, model and catalog name, the room roles, and the
    // lot's door and shape. States that change while characters use the building, such as open doors, are left out, and the pieces
    // are summed so their order does not count. Undoing an edit gives the building its earlier fingerprint back.
    static class StructureSignature
    {
        const long Offset = -3750763034362895579;
        const long Prime = 1099511628211;

        public static long Of(Structure House)
        {
            long Sum = 0;
            foreach (BuildingItem Part in House.Buildings)
            {
                long Hash = AddPiece(Offset, Part);
                Hash = Add(Hash, Convert.ToInt32(Part.Kind));
                Sum = Combine(Sum, Hash);
            }
            foreach (FurnitureItem Prop in House.Furniture)
            {
                long Hash = AddPiece(Add(Offset, -1), Prop);
                Hash = Add(Hash, Convert.ToInt32(Prop.Kind));
                Hash = Add(Hash, Convert.ToInt32(Prop.Upright));
                Sum = Combine(Sum, Hash);
            }
            foreach (RoomRoleMark Mark in House.ListRoomRoles)
            {
                long Hash = AddVector(Add(Offset, -2), Mark.Point);
                Hash = Add(Hash, Convert.ToInt32(Mark.Role));
                Sum = Combine(Sum, Hash);
            }

            long Shape = Add(Offset, -3);
            BuildingZone Lot = House.Lot;
            if (Lot != null)
            {
                Shape = AddVector(Shape, Lot.Door);
                Shape = AddFloat(Shape, Lot.Level);
                foreach (LotRect Rect in Lot.Rects)
                {
                    Shape = AddFloat(Shape, Rect.Center.X);
                    Shape = AddFloat(Shape, Rect.Center.Y);
                    Shape = AddFloat(Shape, Rect.Half.X);
                    Shape = AddFloat(Shape, Rect.Half.Y);
                    Shape = AddFloat(Shape, Rect.Angle);
                }
            }
            return Combine(Sum, Shape);
        }

        static long AddPiece(long Hash, PlacedPiece Piece)
        {
            Hash = AddVector(Hash, Piece.Position);
            Hash = AddFloat(Hash, Piece.Width);
            Hash = AddFloat(Hash, Piece.Length);
            Hash = AddFloat(Hash, Piece.Height);
            Hash = AddFloat(Hash, Piece.Angle);
            Hash = Add(Hash, Piece.Floor);
            Hash = AddText(Hash, Piece.Model);
            return AddText(Hash, Piece.Interaction);
        }

        static long AddVector(long Hash, Vector3 Value)
        {
            Hash = AddFloat(Hash, Value.X);
            Hash = AddFloat(Hash, Value.Y);
            return AddFloat(Hash, Value.Z);
        }

        static long AddFloat(long Hash, float Value)
        {
            return Add(Hash, BitConverter.SingleToInt32Bits(Value));
        }

        static long AddText(long Hash, string Value)
        {
            if (string.IsNullOrEmpty(Value))
            {
                return Add(Hash, 0);
            }
            foreach (char Letter in Value)
            {
                Hash = Add(Hash, Letter);
            }
            return Add(Hash, Value.Length);
        }

        static long Add(long Hash, int Value)
        {
            unchecked
            {
                return (Hash ^ Value) * Prime;
            }
        }

        // Mixes a piece's hash before summing it so that two different pieces rarely cancel each other.
        static long Combine(long Sum, long Hash)
        {
            unchecked
            {
                return Sum + (Hash ^ (Hash >> 29)) * Prime;
            }
        }
    }
}
