using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bare rock of the caverns. Its faces all end the same way, a round stone joins those that meet around a corner of rock, and its ground and ceilings go on from cell
    // to cell without a seam.
    public sealed class CavernMasonry : DungeonMasonry
    {
        const string ModelRoot = "Content/Life Sim/Assets/Models/Dungeon Cavern/";
        const int FaceCount = 4;
        const int BrowCount = 2;
        const int ColumnCount = 2;
        // The ground repeats every this many cells, both ways.
        const int GroundSpan = 4;
        const float CellMeters = DungeonKit.CellSize / PracticeMath.UnitsPerMeter;
        const float HallMeters = DungeonKit.HallHeight / PracticeMath.UnitsPerMeter;
        const float CourseMeters = DungeonKit.CourseHeight / PracticeMath.UnitsPerMeter;
        const float WallMeters = DungeonKit.WallThickness / PracticeMath.UnitsPerMeter;
        const float GroundMeters = GroundThickness / PracticeMath.UnitsPerMeter;
        const float ColumnMeters = 0.8f;
        // The core of a corner stone, which stops people. It stands far enough behind the corner to stay in the rock between both walls.
        const float CornerMeters = 0.1f;

        readonly List<DungeonPiece> ListLowFace;
        readonly List<DungeonPiece> ListHighFace;
        readonly List<DungeonPiece> ListBrow;
        readonly List<DungeonPiece> ListLowColumn;
        readonly List<DungeonPiece> ListHighColumn;
        // Row after row.
        readonly List<DungeonPiece> ListGround;
        readonly List<DungeonPiece> ListCeiling;
        readonly DungeonPiece LowCorner;
        readonly DungeonPiece HighCorner;
        readonly DungeonPiece Block;
        readonly DungeonPiece Steps;

        public CavernMasonry()
            : base(false)
        {
            ListLowFace = AddPieces("Cavern Low Face", FaceCount, CellMeters, HallMeters, WallMeters);
            ListHighFace = AddPieces("Cavern High Face", FaceCount, CellMeters, HallMeters + CourseMeters, WallMeters);
            ListBrow = AddPieces("Cavern Brow", BrowCount, CellMeters, CourseMeters, WallMeters);
            ListLowColumn = AddPieces("Cavern Low Column", ColumnCount, ColumnMeters, HallMeters, ColumnMeters);
            ListHighColumn = AddPieces("Cavern High Column", ColumnCount, ColumnMeters, HallMeters + CourseMeters, ColumnMeters);
            ListGround = AddPieces("Cavern Ground", GroundSpan * GroundSpan, CellMeters, GroundMeters, CellMeters);
            ListCeiling = AddPieces("Cavern Ceiling", GroundSpan * GroundSpan, CellMeters, GroundMeters, CellMeters);
            LowCorner = AddCorner("Cavern Low Corner", HallMeters);
            HighCorner = AddCorner("Cavern High Corner", HallMeters + CourseMeters);
            Block = AddPiece(new DungeonPiece(ModelRoot + "Cavern Block.glb", CellMeters, CourseMeters, WallMeters));

            float RiseMeters = DungeonKit.Rise / PracticeMath.UnitsPerMeter;
            Steps = AddPiece(new DungeonPiece(ModelRoot + "Cavern Steps.glb", CellMeters, RiseMeters, CellMeters));
            AddStepBarriers(Steps, CellMeters, RiseMeters);
        }

        public override void LayWall(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            List<DungeonPiece> ListFace = ListLowFace;
            if (Run.Top > DungeonKit.HallHeight)
            {
                ListFace = ListHighFace;
            }

            // Around a corner of rock, both walls go all the way to the stone that rounds it.
            Vector2 End = Run.End;
            if (Run.EndReach > 0f)
            {
                End = Run.GetBuiltEnd();
            }

            LayFaces(Run.Start, End, Run, ListFace, Floor, ListBuilding);
        }

        public override void LayMouth(DungeonWallRun Run, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            if (Run.Top > Run.Base)
            {
                LayFaces(Run.Start, Run.End, Run, ListBrow, Floor, ListBuilding);
            }
        }

        // Nobody built doorways in there.
        public override void LayDoorway(Vector2 FrontCenter, Vector2 IntoRoom, float Level, List<BuildingItem> ListBuilding)
        {
        }

        public override void LayCorner(DungeonJuttingCorner RockCorner, List<BuildingItem> ListBuilding)
        {
            DungeonPiece Corner = LowCorner;
            if (RockCorner.Top > DungeonKit.HallHeight)
            {
                Corner = HighCorner;
            }

            ListBuilding.Add(Corner.Create(BuildingKind.Wall, RockCorner.Position, 0f, DungeonKit.GetAngle(RockCorner.Facing)));
        }

        public override void LayPillar(Vector2 Center, float Ceiling, int Hash, List<BuildingItem> ListBuilding)
        {
            List<DungeonPiece> ListColumn = ListLowColumn;
            if (Ceiling > DungeonKit.HallHeight)
            {
                ListColumn = ListHighColumn;
            }

            ListBuilding.Add(ListColumn[Hash % ColumnCount].Create(BuildingKind.Beam, Center, 0f, Hash / ColumnCount % 4 * MathHelper.PiOver2));
        }

        public override BuildingItem CreateGround(Point Cell, float Level, int Hash)
        {
            return GetSpanPiece(ListGround, Cell).Create(BuildingKind.Floor, DungeonKit.GetCenter(Cell), Level + GroundLift - GroundThickness, 0f);
        }

        public override BuildingItem CreateCeiling(Point Cell, float Level, int Hash)
        {
            BuildingItem Rock = GetSpanPiece(ListCeiling, Cell).Create(BuildingKind.Roof, DungeonKit.GetCenter(Cell), Level, 0f);
            Rock.Floor = 1;
            return Rock;
        }

        public override BuildingItem CreateSteps(Vector2 Center, Vector2 Climb, float Level)
        {
            return Steps.Create(BuildingKind.Stairs, Center, Level, DungeonKit.GetAngle(-Climb));
        }

        protected override BuildingItem CreateBlock(Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, float Thickness)
        {
            return Block.CreateBehind(BuildingKind.Wall, FrontCenter, Facing, Level, Width, Height, Thickness);
        }

        static void LayFaces(Vector2 Start, Vector2 End, DungeonWallRun Run, List<DungeonPiece> ListFace, DungeonFloor Floor, List<BuildingItem> ListBuilding)
        {
            int FaceCount = DungeonWallRun.CountParts(Vector2.Distance(Start, End), DungeonKit.CellSize);
            Vector2 Face = (End - Start) / FaceCount;
            for (int F = 0; F < FaceCount; F++)
            {
                Vector2 FrontCenter = Start + Face * (F + 0.5f);
                Point Place = FrontCenter.ToPoint();
                DungeonPiece ChosenFace = ListFace[Floor.VisualHash(Place.X, Place.Y) % ListFace.Count];
                float Height = Run.Top - Run.Base;
                ListBuilding.Add(ChosenFace.CreateBehind(BuildingKind.Wall, FrontCenter, Run.GetFacing(), Run.Base, Face.Length(), Height, DungeonKit.WallThickness));
            }
        }

        static DungeonPiece GetSpanPiece(List<DungeonPiece> ListSpan, Point Cell)
        {
            return ListSpan[Cell.Y % GroundSpan * GroundSpan + Cell.X % GroundSpan];
        }

        DungeonPiece AddCorner(string Name, float Height)
        {
            DungeonPiece Corner = AddPiece(new DungeonPiece(ModelRoot + Name + ".glb", CornerMeters, Height, CornerMeters));
            return Corner.AddBarrier(new Vector3(CornerMeters * -0.5f, 0f, CornerMeters * -2.5f), new Vector3(CornerMeters * 0.5f, Height, CornerMeters * -1.5f));
        }

        List<DungeonPiece> AddPieces(string Name, int Count, float Width, float Height, float Length)
        {
            List<DungeonPiece> ListPiece = new List<DungeonPiece>();
            for (int P = 1; P <= Count; P++)
            {
                ListPiece.Add(AddPiece(new DungeonPiece(ModelRoot + Name + " " + P + ".glb", Width, Height, Length)));
            }

            return ListPiece;
        }
    }
}
