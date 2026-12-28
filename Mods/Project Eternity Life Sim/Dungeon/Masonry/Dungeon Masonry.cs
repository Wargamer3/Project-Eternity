using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Builds what stands and lies around the people of one kind of dungeon: its walls, its ground and its ceilings, each kind out of its own pieces. Hashes, from the
    // floor, choose among pieces that go in the same place.
    public abstract class DungeonMasonry
    {
        // How far the ground shows above the level that carries people.
        protected const float GroundLift = 0.35f;
        protected const float GroundThickness = 0.21f * PracticeMath.UnitsPerMeter;
        // The face of a raised floor stands this far in front of the floor's own side.
        const float LedgeLift = 0.5f;
        const float ParapetHeight = 0.9f * PracticeMath.UnitsPerMeter;
        const float ParapetThickness = 0.18f * PracticeMath.UnitsPerMeter;
        // How far down the stairs to the floor below are seen to go.
        const float ShaftDepth = 2.2f * PracticeMath.UnitsPerMeter;
        // How far the stones over the way at the foot of a shaft hang into it.
        const float ShaftLintelHeight = 0.6f * PracticeMath.UnitsPerMeter;

        // Whether the mouths of its halls have jambs and beams, which also stand where a hall goes on in another theme.
        public readonly bool FramesHalls;
        readonly List<DungeonPiece> ListPiece;

        protected DungeonMasonry(bool FramesHalls)
        {
            this.FramesHalls = FramesHalls;
            ListPiece = new List<DungeonPiece>();
        }

        public void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            foreach (DungeonPiece Piece in ListPiece)
            {
                Piece.Register(DicFittedModels);
            }
        }

        // The wall of a room or of a hall, from the ground to the ceiling.
        public abstract void LayWall(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding);

        // Over the way from a room into a hall, seen from the room: from the ceiling of the hall to the one of the room, which may be as low.
        public abstract void LayMouth(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding);

        // Where a hall one cell wide enters a room.
        public abstract void LayDoorway(Vector2 FrontCenter, Vector2 IntoRoom, float Level, List<BuildingItem> ListBuilding);

        // Where two walls meet around a corner of rock that juts into the open.
        public abstract void LayCorner(DungeonJuttingCorner RockCorner, List<BuildingItem> ListBuilding);

        // The rock that stands alone in a cell of a room.
        public abstract void LayPillar(Vector2 Center, float Ceiling, int Hash, List<BuildingItem> ListBuilding);

        public abstract BuildingItem CreateGround(Point Cell, float Level, int Hash);

        public abstract BuildingItem CreateCeiling(Point Cell, float Level, int Hash);

        // A flight up to a raised floor, one cell long.
        public abstract BuildingItem CreateSteps(Vector2 Center, Vector2 Climb, float Level);

        // Plain masonry of any size, behind the line of its front.
        protected abstract BuildingItem CreateBlock(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, float Thickness);

        // The face of a raised floor, up to the ground that covers it, so nothing bars the raised floor's edge.
        public void LayLedge(DungeonWallRun Run, List<BuildingItem> ListBuilding)
        {
            Vector2 Start = Run.GetBuiltStart();
            Vector2 End = Run.GetBuiltEnd();
            Vector2 Facing = Run.GetFacing();
            int StoneCount = DungeonWallRun.CountParts(Vector2.Distance(Start, End), DungeonKit.CellSize);
            Vector2 Stone = (End - Start) / StoneCount;
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Start + Stone * (S + 0.5f) + Facing * LedgeLift;
                float Height = Run.Top - Run.Base + GroundLift - GroundThickness;
                ListBuilding.Add(CreateBlock(FrontCenter, Facing, Run.Base, Stone.Length(), Height, DungeonKit.WallThickness));
            }
        }

        // A side of the shaft that stairs go down in, under the ground around it.
        public BuildingItem CreateShaftWall(Vector2 FrontCenter, Vector2 Facing, float Level)
        {
            return CreateBlock(FrontCenter, Facing, Level - ShaftDepth, DungeonKit.CellSize, ShaftDepth - GroundThickness, DungeonKit.WallThickness);
        }

        // The side of the shaft the stairs lead under: open at their foot, on the dark.
        public BuildingItem CreateShaftLintel(Vector2 FrontCenter, Vector2 Facing, float Level)
        {
            return CreateBlock(FrontCenter, Facing, Level - GroundThickness - ShaftLintelHeight, DungeonKit.CellSize, ShaftLintelHeight, DungeonKit.WallThickness);
        }

        // A low wall along the edge of a shaft, that keeps people from falling in.
        public BuildingItem CreateParapet(Vector2 EdgeCenter, Vector2 Facing, float Level)
        {
            return CreateBlock(EdgeCenter + Facing * ParapetThickness, Facing, Level, DungeonKit.CellSize, ParapetHeight, ParapetThickness);
        }

        // Whether the stone, once in the world, closes a room or a hall. The faces of raised floors, the parapets and the sides of the shafts don't.
        public static bool IsHallWall(BuildingItem Stone)
        {
            bool IsWall = Stone.Kind == BuildingKind.Wall || Stone.Kind == BuildingKind.Door;
            return IsWall && Stone.Height > ParapetHeight && Stone.Position.Z >= DungeonPlace.GroundLevel;
        }

        public static bool IsCeiling(BuildingItem Stone)
        {
            return Stone.Kind == BuildingKind.Roof;
        }

        public static bool IsPillar(BuildingItem Stone)
        {
            return Stone.Kind == BuildingKind.Beam;
        }

        // The boxes of four steps that climb toward the back of a flight.
        protected static void AddStepBarriers(DungeonPiece Flight, float Width, float Height)
        {
            const int StepCount = 4;
            for (int S = 0; S < StepCount; S++)
            {
                float Front = Width * (0.5f - (S + 1f) / StepCount);
                Flight.AddBarrier(new Vector3(Width * -0.5f, 0f, Front), new Vector3(Width * 0.5f, Height * (S + 1f) / StepCount, Front + Width / StepCount));
            }
        }

        protected DungeonPiece AddPiece(DungeonPiece Piece)
        {
            ListPiece.Add(Piece);
            return Piece;
        }
    }
}
