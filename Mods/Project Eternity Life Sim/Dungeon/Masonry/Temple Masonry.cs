using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The sandstone of the temples: carved walls under a frieze, a gate wherever a hall enters a room, and columns.
    public sealed class TempleMasonry : DungeonMasonry
    {
        const string ModelRoot = "Content/Life Sim/Assets/Models/Dungeon Temple/";
        const float CellMeters = DungeonKit.CellSize / PracticeMath.UnitsPerMeter;
        const float HallMeters = DungeonKit.HallHeight / PracticeMath.UnitsPerMeter;
        const float CourseMeters = DungeonKit.CourseHeight / PracticeMath.UnitsPerMeter;
        const float WallMeters = DungeonKit.WallThickness / PracticeMath.UnitsPerMeter;
        const float GroundMeters = GroundThickness / PracticeMath.UnitsPerMeter;
        const float ColumnMeters = 0.95f;
        const float PostWidth = 0.5f;
        const float PostLength = 0.62f;
        const float LintelHeight = 0.55f;
        const float LintelLength = 0.55f;
        const float PilasterMeters = 0.36f;
        // One wall out of this many is carved.
        const int CarvingEvery = 3;
        const int PavingCount = 3;

        readonly DungeonPiece PlainWall;
        readonly DungeonPiece CarvedWall;
        readonly DungeonPiece Frieze;
        readonly DungeonPiece Post;
        readonly DungeonPiece Lintel;
        readonly DungeonPiece LowPilaster;
        readonly DungeonPiece HighPilaster;
        readonly DungeonPiece LowColumn;
        readonly DungeonPiece HighColumn;
        readonly List<DungeonPiece> ListPaving;
        readonly DungeonPiece Ceiling;
        readonly DungeonPiece Block;
        readonly DungeonPiece Steps;

        public TempleMasonry()
            : base(true)
        {
            PlainWall = AddPiece(new DungeonPiece(ModelRoot + "Temple Wall 1.glb", CellMeters, HallMeters, WallMeters));
            CarvedWall = AddPiece(new DungeonPiece(ModelRoot + "Temple Wall 2.glb", CellMeters, HallMeters, WallMeters));
            Frieze = AddPiece(new DungeonPiece(ModelRoot + "Temple Frieze.glb", CellMeters, CourseMeters, WallMeters));
            Post = AddPiece(new DungeonPiece(ModelRoot + "Temple Post.glb", PostWidth, HallMeters, PostLength));
            Lintel = AddPiece(new DungeonPiece(ModelRoot + "Temple Lintel.glb", CellMeters, LintelHeight, LintelLength));
            LowPilaster = AddPiece(new DungeonPiece(ModelRoot + "Temple Low Pilaster.glb", PilasterMeters, HallMeters, PilasterMeters));
            HighPilaster = AddPiece(new DungeonPiece(ModelRoot + "Temple High Pilaster.glb", PilasterMeters, HallMeters + CourseMeters, PilasterMeters));
            LowColumn = AddPiece(new DungeonPiece(ModelRoot + "Temple Low Column.glb", ColumnMeters, HallMeters, ColumnMeters));
            HighColumn = AddPiece(new DungeonPiece(ModelRoot + "Temple High Column.glb", ColumnMeters, HallMeters + CourseMeters, ColumnMeters));
            Ceiling = AddPiece(new DungeonPiece(ModelRoot + "Temple Ceiling.glb", CellMeters, GroundMeters, CellMeters));
            Block = AddPiece(new DungeonPiece(ModelRoot + "Temple Block.glb", CellMeters, CourseMeters, WallMeters));
            ListPaving = new List<DungeonPiece>();
            for (int P = 1; P <= PavingCount; P++)
            {
                ListPaving.Add(AddPiece(new DungeonPiece(ModelRoot + "Temple Paving " + P + ".glb", CellMeters, GroundMeters, CellMeters)));
            }

            float RiseMeters = DungeonKit.Rise / PracticeMath.UnitsPerMeter;
            Steps = AddPiece(new DungeonPiece(ModelRoot + "Temple Steps.glb", CellMeters, RiseMeters, CellMeters));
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
                Point Place = FrontCenter.ToPoint();
                DungeonPiece ChosenWall = PlainWall;
                if (Run.RoomId >= 0 && Floor.VisualHash(Place.X, Place.Y) % CarvingEvery == 0)
                {
                    ChosenWall = CarvedWall;
                }

                ListBuilding.Add(ChosenWall.CreateBehind(BuildingKind.Wall, FrontCenter, Run.GetFacing(), Run.Base, Stone.Length(), DungeonKit.HallHeight, DungeonKit.WallThickness));
                if (Run.Top > DungeonKit.HallHeight)
                {
                    LayFrieze(FrontCenter, Run, DungeonKit.HallHeight, Stone.Length(), ListBuilding);
                }
            }
        }

        // A post on each side and a lintel across, whether the room goes higher or not.
        public override void LayMouth(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            int StoneCount = DungeonWallRun.CountParts(Run.GetLength(), DungeonKit.CellSize);
            Vector2 Stone = (Run.End - Run.Start) / StoneCount;
            Vector2 Direction = Run.GetDirection();
            Vector2 Middle = Run.GetFacing() * DungeonKit.WallThickness * -0.5f;
            float Angle = DungeonKit.GetAngle(Run.GetFacing());
            for (int S = 0; S < StoneCount; S++)
            {
                Vector2 FrontCenter = Run.Start + Stone * (S + 0.5f);
                float LintelLevel = Run.Base - LintelHeight * PracticeMath.UnitsPerMeter;
                BuildingItem Beam = Lintel.Create(BuildingKind.Wall, FrontCenter + Middle, LintelLevel, Angle);
                Beam.Width = Stone.Length();
                ListBuilding.Add(Beam);
                if (Run.Top > Run.Base)
                {
                    LayFrieze(FrontCenter, Run, Run.Base, Stone.Length(), ListBuilding);
                }
            }

            ListBuilding.Add(Post.Create(BuildingKind.Wall, Run.Start + Middle, 0f, Angle));
            ListBuilding.Add(Post.Create(BuildingKind.Wall, Run.End + Middle, 0f, Angle));
        }

        // Its mouth has a gate already.
        public override void LayDoorway(Vector2 FrontCenter, Vector2 IntoRoom, float Level, List<BuildingItem> ListBuilding)
        {
        }

        public override void LayCorner(DungeonJuttingCorner RockCorner, List<BuildingItem> ListBuilding)
        {
            // The doorway of a hall has its own.
            if (RockCorner.IsMouth)
            {
                return;
            }

            DungeonPiece Pilaster = LowPilaster;
            if (RockCorner.Top > DungeonKit.HallHeight)
            {
                Pilaster = HighPilaster;
            }

            ListBuilding.Add(Pilaster.Create(BuildingKind.Wall, RockCorner.Position, 0f, DungeonKit.GetAngle(RockCorner.Facing)));
        }

        public override void LayPillar(Vector2 Center, float Ceiling, int Hash, List<BuildingItem> ListBuilding)
        {
            DungeonPiece Column = LowColumn;
            if (Ceiling > DungeonKit.HallHeight)
            {
                Column = HighColumn;
            }

            ListBuilding.Add(Column.Create(BuildingKind.Beam, Center, 0f, 0f));
        }

        public override BuildingItem CreateGround(Point Cell, float Level, int Hash)
        {
            DungeonPiece Paving = ListPaving[Hash % PavingCount];
            float Angle = Hash / PavingCount % 4 * MathHelper.PiOver2;
            return Paving.Create(BuildingKind.Floor, DungeonKit.GetCenter(Cell), Level + GroundLift - GroundThickness, Angle);
        }

        public override BuildingItem CreateCeiling(Point Cell, float Level, int Hash)
        {
            BuildingItem Coffer = Ceiling.Create(BuildingKind.Roof, DungeonKit.GetCenter(Cell), Level, 0f);
            Coffer.Floor = 1;
            return Coffer;
        }

        public override BuildingItem CreateSteps(Vector2 Center, Vector2 Climb, float Level)
        {
            return Steps.Create(BuildingKind.Stairs, Center, Level, DungeonKit.GetAngle(-Climb));
        }

        protected override BuildingItem CreateBlock(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, float Thickness)
        {
            return Block.CreateBehind(BuildingKind.Wall, FrontCenter, Facing, Level, Width, Height, Thickness);
        }

        void LayFrieze(Vector2 FrontCenter, DungeonWallRun Run, float Level, float Width, List<BuildingItem> ListBuilding)
        {
            ListBuilding.Add(Frieze.CreateBehind(BuildingKind.Wall, FrontCenter, Run.GetFacing(), Level, Width, Run.Top - Level, DungeonKit.WallThickness));
        }
    }
}
