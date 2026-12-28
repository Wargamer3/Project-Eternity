using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The gothic stones of the crypts: walls in courses about as high as a person, broken by niches in the rooms, and pointed arches.
    public sealed class GothicMasonry : DungeonMasonry
    {
        const string ModelRoot = "Content/Life Sim/Assets/Models/Dungeon HD/";
        // One stone out of this many has a niche on a room's bottom course.
        const int NicheEvery = 3;
        // The jambs go into the walls on both sides, so the opening is about a meter wide.
        const float DoorwayWidth = 2.7f * PracticeMath.UnitsPerMeter;
        const float DoorwayThickness = 0.45f * PracticeMath.UnitsPerMeter;
        const float PillarWidth = 1.05f * PracticeMath.UnitsPerMeter;

        readonly DungeonPiece PlainWall;
        readonly DungeonPiece NicheWall;
        readonly DungeonPiece Paving;
        readonly DungeonPiece Doorway;
        readonly DungeonPiece Steps;
        readonly DungeonPiece Column;

        public GothicMasonry()
            : base(false)
        {
            PlainWall = AddPiece(new DungeonPiece(ModelRoot + "Dungeon Wall 2.glb", 0.874512f, 0.999512f, 0.23877f));
            NicheWall = AddPiece(new DungeonPiece(ModelRoot + "Dungeon Wall 1.glb", 0.925292f, 0.999512f, 0.194824f));
            Paving = AddPiece(new DungeonPiece(ModelRoot + "Dungeon Floor 1.glb", 0.999512f, 0.141113f, 0.998536f));
            Column = AddPiece(new DungeonPiece(ModelRoot + "Dungeon Column 1.glb", 0.338f, 1f, 0.346f));

            BoundingBox DoorwayBounds = new BoundingBox(new Vector3(-0.470459f, 0f, -0.145752f), new Vector3(0.470459f, 0.999512f, 0.145752f));
            Doorway = AddPiece(new DungeonPiece(ModelRoot + "Dungeon Doorway 1.glb", DoorwayBounds));
            Doorway.AddBarrier(DoorwayBounds.Min, new Vector3(-0.18f, 0.999512f, 0.145752f));
            Doorway.AddBarrier(new Vector3(0.18f, 0f, -0.145752f), DoorwayBounds.Max);
            Doorway.AddBarrier(new Vector3(-0.18f, 0.7f, -0.145752f), new Vector3(0.18f, 0.999512f, 0.145752f));

            BoundingBox StepsBounds = new BoundingBox(new Vector3(-0.499756f, 0f, -0.38501f), new Vector3(0.499756f, 0.312988f, 0.38501f));
            Steps = AddPiece(new DungeonPiece(ModelRoot + "Dungeon Half Stair.glb", StepsBounds));
            Steps.AddBarrier(new Vector3(-0.499756f, 0f, 0.225f), new Vector3(0.499756f, 0.083f, 0.38501f));
            Steps.AddBarrier(new Vector3(-0.499756f, 0f, 0.045f), new Vector3(0.499756f, 0.16f, 0.225f));
            Steps.AddBarrier(new Vector3(-0.499756f, 0f, -0.135f), new Vector3(0.499756f, 0.235f, 0.045f));
            Steps.AddBarrier(StepsBounds.Min, new Vector3(0.499756f, 0.312988f, -0.135f));
        }

        public override void LayWall(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            Vector2 Start = Run.GetBuiltStart();
            Vector2 End = Run.GetBuiltEnd();
            int StoneCount = DungeonWallRun.CountParts(Vector2.Distance(Start, End), DungeonKit.CellSize);
            int CourseCount = DungeonWallRun.CountParts(Run.Top - Run.Base, DungeonKit.CourseHeight);
            Vector2 Stone = (End - Start) / StoneCount;
            float CourseHeight = (Run.Top - Run.Base) / CourseCount;
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Start + Stone * (S + 0.5f);
                bool HasNiche = Run.RoomId >= 0 && Floor.VisualHash(FrontCenter.ToPoint().X, FrontCenter.ToPoint().Y) % NicheEvery == 0;
                for (int C = 0; C < CourseCount; C++)
                {
                    DungeonPiece Course = PlainWall;
                    if (HasNiche && C == 0)
                    {
                        Course = NicheWall;
                    }

                    float Level = Run.Base + CourseHeight * C;
                    ListBuilding.Add(Course.CreateBehind(BuildingKind.Wall, FrontCenter, Run.GetFacing(), Level, Stone.Length(), CourseHeight, DungeonKit.WallThickness));
                }
            }
        }

        public override void LayMouth(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            if (Run.Top <= Run.Base)
            {
                return;
            }

            int StoneCount = DungeonWallRun.CountParts(Run.GetLength(), DungeonKit.CellSize);
            Vector2 Stone = (Run.End - Run.Start) / StoneCount;
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Run.Start + Stone * (S + 0.5f);
                ListBuilding.Add(CreateBlock(FrontCenter, Run.GetFacing(), Run.Base, Stone.Length(), Run.Top - Run.Base, DungeonKit.WallThickness));
            }
        }

        // A pointed arch, in line with the wall of the room.
        public override void LayDoorway(Vector2 FrontCenter, Vector2 IntoRoom, float Level, List<BuildingItem> ListBuilding)
        {
            Vector2 Center = FrontCenter - IntoRoom * DungeonKit.WallThickness * 0.5f;
            float Angle = DungeonKit.GetAngle(IntoRoom);
            ListBuilding.Add(Doorway.Create(BuildingKind.Door, Center, Level, Angle, DoorwayWidth, DungeonKit.HallHeight, DoorwayThickness));
        }

        public override void LayCorner(DungeonJuttingCorner RockCorner, List<BuildingItem> ListBuilding)
        {
        }

        public override void LayPillar(Vector2 Center, float Ceiling, int Hash, List<BuildingItem> ListBuilding)
        {
            ListBuilding.Add(Column.Create(BuildingKind.Beam, Center, 0f, 0f, PillarWidth, Ceiling, PillarWidth));
        }

        public override BuildingItem CreateGround(Point Cell, float Level, int Hash)
        {
            Vector2 Center = DungeonKit.GetCenter(Cell);
            float Angle = Hash % 4 * MathHelper.PiOver2;
            return Paving.Create(BuildingKind.Floor, Center, Level + GroundLift - GroundThickness, Angle, DungeonKit.CellSize, GroundThickness, DungeonKit.CellSize);
        }

        // The same paving seen from below.
        public override BuildingItem CreateCeiling(Point Cell, float Level, int Hash)
        {
            Vector2 Center = DungeonKit.GetCenter(Cell);
            float Angle = Hash / 4 % 4 * MathHelper.PiOver2;
            BuildingItem Stone = Paving.Create(BuildingKind.Roof, Center, Level, Angle, DungeonKit.CellSize, GroundThickness, DungeonKit.CellSize);
            Stone.Floor = 1;
            Stone.Roll = MathHelper.Pi;
            return Stone;
        }

        public override BuildingItem CreateSteps(Vector2 Center, Vector2 Climb, float Level)
        {
            return Steps.Create(BuildingKind.Stairs, Center, Level, DungeonKit.GetAngle(-Climb), DungeonKit.CellSize, DungeonKit.Rise, DungeonKit.CellSize);
        }

        protected override BuildingItem CreateBlock(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, float Thickness)
        {
            return PlainWall.CreateBehind(BuildingKind.Wall, FrontCenter, Facing, Level, Width, Height, Thickness);
        }
    }
}
