using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lays the stones of a wall run, whichever way it goes: the run is shared into stones about a cell long, in courses about a course high.
    public sealed class DungeonWallLayer
    {
        // One stone out of this many has a niche on a room's bottom course.
        const int NicheEvery = 3;

        readonly DungeonFloor Floor;

        public DungeonWallLayer(DungeonFloor Floor)
        {
            this.Floor = Floor;
        }

        // A wall as high as the room: niches break the bottom course of the rooms, and the halls stay plain.
        public void LayWall(DungeonWallRun Run, DungeonRoomLayout Room)
        {
            Vector2 End = GetBuiltEnd(Run);
            Vector2 Direction = Run.GetDirection();
            Vector2 Facing = Run.GetFacing();
            float Length = Vector2.Distance(Run.Start, End);
            int StoneCount = CountParts(Length, DungeonKit.CellSize);
            int CourseCount = CountParts(Run.Top - Run.Base, DungeonKit.CourseHeight);
            float StoneWidth = Length / StoneCount;
            float CourseHeight = (Run.Top - Run.Base) / CourseCount;
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Run.Start + Direction * StoneWidth * (S + 0.5f);
                for (int C = 0; C < CourseCount; C++)
                {
                    bool HasNiche = Run.RoomId >= 0 && C == 0 && CourseCount > 1 && GetHash(FrontCenter) % NicheEvery == 0;
                    Room.ListBuilding.Add(DungeonKit.CreateWall(FrontCenter, Facing, Run.Base + CourseHeight * C, StoneWidth, CourseHeight, HasNiche));
                }
            }
        }

        // The face of a raised floor.
        public void LayLedge(DungeonWallRun Run, DungeonRoomLayout Room)
        {
            Vector2 End = GetBuiltEnd(Run);
            Vector2 Direction = Run.GetDirection();
            float Length = Vector2.Distance(Run.Start, End);
            int StoneCount = CountParts(Length, DungeonKit.CellSize);
            float StoneWidth = Length / StoneCount;
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Run.Start + Direction * StoneWidth * (S + 0.5f);
                Room.ListBuilding.Add(DungeonKit.CreateLedge(FrontCenter, Run.GetFacing(), Run.Base, StoneWidth, Run.Top - Run.Base));
            }
        }

        // The stones of two walls that meet stand behind their lines. In a room's corner the first wall goes on to close the outside, and
        // around a corner that juts out it stops short, so the second wall's stones never share a face with its own.
        static Vector2 GetBuiltEnd(DungeonWallRun Run)
        {
            switch (Run.EndTurn)
            {
                case DungeonWallRun.Turns.Closing:
                    return Run.End + Run.GetDirection() * DungeonKit.WallThickness;

                case DungeonWallRun.Turns.Opening:
                    return Run.End - Run.GetDirection() * DungeonKit.WallThickness;

                default:
                    return Run.End;
            }
        }

        static int CountParts(float Length, float PartLength)
        {
            return Math.Max(1, Convert.ToInt32(MathF.Round(Length / PartLength)));
        }

        int GetHash(Vector2 Point)
        {
            return Floor.VisualHash(Convert.ToInt32(Point.X), Convert.ToInt32(Point.Y));
        }
    }
}
