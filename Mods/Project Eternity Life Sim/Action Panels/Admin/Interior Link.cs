using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A way between two rooms: a doorway, a flight of stairs or a ladder, with the point a character stands on at each end.
    public sealed class InteriorLink
    {
        public enum Kinds { Door, Stairs, Ladder }

        public readonly Kinds Kind;
        public readonly PlacedPiece Piece;
        public readonly int FirstRoom;
        // Structure-local X and Y, absolute height.
        public readonly Vector3 FirstPoint;
        public readonly int SecondRoom;
        public readonly Vector3 SecondPoint;
        // The prop standing on one of the ends, or null when the way is clear.
        public readonly FurnitureItem Blocker;

        public InteriorLink(Kinds Kind, PlacedPiece Piece, int FirstRoom, Vector3 FirstPoint, int SecondRoom, Vector3 SecondPoint, FurnitureItem Blocker)
        {
            this.Kind = Kind;
            this.Piece = Piece;
            this.FirstRoom = FirstRoom;
            this.FirstPoint = FirstPoint;
            this.SecondRoom = SecondRoom;
            this.SecondPoint = SecondPoint;
            this.Blocker = Blocker;
        }

        public bool IsBlocked()
        {
            return Blocker != null;
        }

        public bool Joins(int Room)
        {
            return FirstRoom == Room || SecondRoom == Room;
        }

        public int GetOtherRoom(int Room)
        {
            if (FirstRoom == Room)
            {
                return SecondRoom;
            }
            return FirstRoom;
        }

        public Vector3 GetPointIn(int Room)
        {
            if (FirstRoom == Room)
            {
                return FirstPoint;
            }
            return SecondPoint;
        }
    }
}
