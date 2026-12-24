using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One straight stretch of wall, from corner to corner, in the floor's units. The people who see it stand on the side it faces, and its
    // stones stand behind the line from Start to End.
    public sealed class DungeonWallRun
    {
        // How the wall goes on at its end: Closing into the corner of a room, or Opening around a corner that juts into it.
        public enum Turns { None, Closing, Opening }

        public readonly int GroupIndex;
        public readonly int RoomId;
        public readonly Vector2 Start;
        public readonly Vector2 End;
        public readonly float Base;
        public readonly float Top;
        public readonly Turns EndTurn;

        public DungeonWallRun(int GroupIndex, int RoomId, Vector2 Start, Vector2 End, float Base, float Top, Turns EndTurn)
        {
            this.GroupIndex = GroupIndex;
            this.RoomId = RoomId;
            this.Start = Start;
            this.End = End;
            this.Base = Base;
            this.Top = Top;
            this.EndTurn = EndTurn;
        }

        public float GetLength()
        {
            return Vector2.Distance(Start, End);
        }

        public Vector2 GetDirection()
        {
            return Vector2.Normalize(End - Start);
        }

        // Where the wall's front looks.
        public Vector2 GetFacing()
        {
            Vector2 Direction = GetDirection();
            return new Vector2(-Direction.Y, Direction.X);
        }
    }
}
