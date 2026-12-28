using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rubble walls of the fortresses, on a foot of dressed stone, with an oak post every few meters, under a ceiling of boards.
    public sealed class FortressMasonry : DungeonMasonry
    {
        const string ModelRoot = "Content/Life Sim/Assets/Models/Dungeon Fortress/";
        const float CellMeters = DungeonKit.CellSize / PracticeMath.UnitsPerMeter;
        const float HallMeters = DungeonKit.HallHeight / PracticeMath.UnitsPerMeter;
        const float CourseMeters = DungeonKit.CourseHeight / PracticeMath.UnitsPerMeter;
        const float WallMeters = DungeonKit.WallThickness / PracticeMath.UnitsPerMeter;
        const float GroundMeters = GroundThickness / PracticeMath.UnitsPerMeter;
        const float PierMeters = 0.95f;
        const float JambWidth = 0.3f;
        const float JambLength = 0.4f;
        const float LintelHeight = 0.42f;
        const float LintelLength = 0.5f;
        const float QuoinMeters = 0.26f;
        // One stretch of wall out of this many begins with a post, the third one first: a post at a corner would stick out of the other wall.
        const int PostEvery = 4;
        const int FirstPost = 2;
        // The picture of the ground goes on over this many cells both ways.
        const int PavingCells = 4;
        const int CeilingCount = 2;

        // The picture of the walls goes on from the first to the second and back.
        readonly DungeonPiece FirstWall;
        readonly DungeonPiece SecondWall;
        readonly DungeonPiece PostWall;
        readonly DungeonPiece FirstFrieze;
        readonly DungeonPiece SecondFrieze;
        readonly DungeonPiece PostFrieze;
        readonly DungeonPiece Jamb;
        readonly DungeonPiece Lintel;
        readonly DungeonPiece LowQuoins;
        readonly DungeonPiece HighQuoins;
        readonly DungeonPiece LowPier;
        readonly DungeonPiece HighPier;
        // Row after row.
        readonly List<DungeonPiece> ListPaving;
        readonly List<DungeonPiece> ListCeiling;
        readonly DungeonPiece Block;
        readonly DungeonPiece Steps;

        public FortressMasonry()
            : base(true)
        {
            FirstWall = AddPiece(new DungeonPiece(ModelRoot + "Fortress Wall 1.glb", CellMeters, HallMeters, WallMeters));
            SecondWall = AddPiece(new DungeonPiece(ModelRoot + "Fortress Wall 2.glb", CellMeters, HallMeters, WallMeters));
            PostWall = AddPiece(new DungeonPiece(ModelRoot + "Fortress Post Wall.glb", CellMeters, HallMeters, WallMeters));
            FirstFrieze = AddPiece(new DungeonPiece(ModelRoot + "Fortress Frieze 1.glb", CellMeters, CourseMeters, WallMeters));
            SecondFrieze = AddPiece(new DungeonPiece(ModelRoot + "Fortress Frieze 2.glb", CellMeters, CourseMeters, WallMeters));
            PostFrieze = AddPiece(new DungeonPiece(ModelRoot + "Fortress Post Frieze.glb", CellMeters, CourseMeters, WallMeters));
            Jamb = AddPiece(new DungeonPiece(ModelRoot + "Fortress Jamb.glb", JambWidth, HallMeters, JambLength));
            Lintel = AddPiece(new DungeonPiece(ModelRoot + "Fortress Lintel.glb", CellMeters, LintelHeight, LintelLength));
            LowQuoins = AddPiece(new DungeonPiece(ModelRoot + "Fortress Low Quoins.glb", QuoinMeters, HallMeters, QuoinMeters));
            HighQuoins = AddPiece(new DungeonPiece(ModelRoot + "Fortress High Quoins.glb", QuoinMeters, HallMeters + CourseMeters, QuoinMeters));
            LowPier = AddPiece(new DungeonPiece(ModelRoot + "Fortress Low Pier.glb", PierMeters, HallMeters, PierMeters));
            HighPier = AddPiece(new DungeonPiece(ModelRoot + "Fortress High Pier.glb", PierMeters, HallMeters + CourseMeters, PierMeters));
            Block = AddPiece(new DungeonPiece(ModelRoot + "Fortress Block.glb", CellMeters, CourseMeters, WallMeters));
            ListPaving = new List<DungeonPiece>();
            for (int P = 1; P <= PavingCells * PavingCells; P++)
            {
                ListPaving.Add(AddPiece(new DungeonPiece(ModelRoot + "Fortress Paving " + P + ".glb", CellMeters, GroundMeters, CellMeters)));
            }

            ListCeiling = new List<DungeonPiece>();
            for (int C = 1; C <= CeilingCount; C++)
            {
                ListCeiling.Add(AddPiece(new DungeonPiece(ModelRoot + "Fortress Ceiling " + C + ".glb", CellMeters, GroundMeters, CellMeters)));
            }

            float RiseMeters = DungeonKit.Rise / PracticeMath.UnitsPerMeter;
            Steps = AddPiece(new DungeonPiece(ModelRoot + "Fortress Steps.glb", CellMeters, RiseMeters, CellMeters));
            AddStepBarriers(Steps, CellMeters, RiseMeters);
        }

        public override void LayWall(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            Vector2 Start = Run.GetBuiltStart();
            Vector2 End = Run.GetBuiltEnd();
            int StoneCount = DungeonWallRun.CountParts(Vector2.Distance(Start, End), DungeonKit.CellSize);
            Vector2 Stone = (End - Start) / StoneCount;
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Start + Stone * (S + 0.5f);
                DungeonPiece Wall = ChoosePiece(S, FirstWall, SecondWall, PostWall);
                ListBuilding.Add(Wall.CreateBehind(BuildingKind.Wall, FrontCenter, Run.GetFacing(), Run.Base, Stone.Length(), DungeonKit.HallHeight, DungeonKit.WallThickness));
                if (Run.Top > DungeonKit.HallHeight)
                {
                    LayFrieze(ChoosePiece(S, FirstFrieze, SecondFrieze, PostFrieze), FrontCenter, Run, DungeonKit.HallHeight, Stone.Length(), ListBuilding);
                }
            }
        }

        // A jamb on each side and beams across, whether the room goes higher or not.
        public override void LayMouth(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            int StoneCount = DungeonWallRun.CountParts(Run.GetLength(), DungeonKit.CellSize);
            Vector2 Stone = (Run.End - Run.Start) / StoneCount;
            Vector2 Middle = Run.GetFacing() * DungeonKit.WallThickness * -0.5f;
            float Angle = DungeonKit.GetAngle(Run.GetFacing());
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Run.Start + Stone * (S + 0.5f);
                BuildingItem Beam = Lintel.Create(BuildingKind.Wall, FrontCenter + Middle, Run.Base - LintelHeight * PracticeMath.UnitsPerMeter, Angle);
                Beam.Width = Stone.Length();
                ListBuilding.Add(Beam);
                if (Run.Top > Run.Base)
                {
                    LayFrieze(ChoosePiece(S + 1, FirstFrieze, SecondFrieze, FirstFrieze), FrontCenter, Run, Run.Base, Stone.Length(), ListBuilding);
                }
            }

            ListBuilding.Add(Jamb.Create(BuildingKind.Wall, Run.Start + Middle, 0f, Angle));
            ListBuilding.Add(Jamb.Create(BuildingKind.Wall, Run.End + Middle, 0f, Angle));
        }

        // Its mouth has jambs already.
        public override void LayDoorway(Vector2 FrontCenter, Vector2 IntoRoom, float Level, List<BuildingItem> ListBuilding)
        {
        }

        public override void LayCorner(DungeonJuttingCorner RockCorner, List<BuildingItem> ListBuilding)
        {
            // The mouth of a hall has its own.
            if (RockCorner.IsMouth)
            {
                return;
            }

            DungeonPiece Quoins = LowQuoins;
            if (RockCorner.Top > DungeonKit.HallHeight)
            {
                Quoins = HighQuoins;
            }

            ListBuilding.Add(Quoins.Create(BuildingKind.Wall, RockCorner.Position, 0f, DungeonKit.GetAngle(RockCorner.Facing)));
        }

        public override void LayPillar(Vector2 Center, float Ceiling, int Hash, List<BuildingItem> ListBuilding)
        {
            DungeonPiece Pier = LowPier;
            if (Ceiling > DungeonKit.HallHeight)
            {
                Pier = HighPier;
            }

            ListBuilding.Add(Pier.Create(BuildingKind.Beam, Center, 0f, 0f));
        }

        public override BuildingItem CreateGround(Point Cell, float Level, int Hash)
        {
            DungeonPiece Paving = ListPaving[Cell.Y % PavingCells * PavingCells + Cell.X % PavingCells];
            return Paving.Create(BuildingKind.Floor, DungeonKit.GetCenter(Cell), Level + GroundLift - GroundThickness, 0f);
        }

        public override BuildingItem CreateCeiling(Point Cell, float Level, int Hash)
        {
            BuildingItem Boards = ListCeiling[Hash % CeilingCount].Create(BuildingKind.Roof, DungeonKit.GetCenter(Cell), Level, 0f);
            Boards.Floor = 1;
            return Boards;
        }

        public override BuildingItem CreateSteps(Vector2 Center, Vector2 Climb, float Level)
        {
            return Steps.Create(BuildingKind.Stairs, Center, Level, DungeonKit.GetAngle(-Climb));
        }

        protected override BuildingItem CreateBlock(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, float Thickness)
        {
            return Block.CreateBehind(BuildingKind.Wall, FrontCenter, Facing, Level, Width, Height, Thickness);
        }

        static void LayFrieze(DungeonPiece Frieze, Vector2 FrontCenter, DungeonWallRun Run, float Level, float Width, List<BuildingItem> ListBuilding)
        {
            ListBuilding.Add(Frieze.CreateBehind(BuildingKind.Wall, FrontCenter, Run.GetFacing(), Level, Width, Run.Top - Level, DungeonKit.WallThickness));
        }

        // The one for the stretch of wall with this index, from the start of its run.
        static DungeonPiece ChoosePiece(int StretchIndex, DungeonPiece First, DungeonPiece Second, DungeonPiece Post)
        {
            if (StretchIndex % PostEvery == FirstPost)
            {
                return Post;
            }

            if (StretchIndex % 2 == 0)
            {
                return First;
            }

            return Second;
        }
    }
}
