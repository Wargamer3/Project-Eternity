using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CSphida::SetUp: a game of Spheda on a floor whose monsters are beaten. The distortion and the ball fall somewhere on it, each of one of the two
    /// colours, and the shots given follow from the way between them.
    /// </summary>
    public class SphedaCourse
    {
        /// <summary>
        /// The dungeons in the open, the second and the third: their shots are counted in a straight line.
        /// </summary>
        private const int FirstOpenDungeon = 1;
        private const int LastOpenDungeon = 2;
        private const float OpenShotDistance = 800f;
        private const float StraightShotDistance = 600f;
        private const float WayShotDistance = 1000f;

        private const int PlaceTries = 1000;
        private const float PinClearance = 60f;
        private const float PinHeight = 30f;
        private const float BallClearance = 40f;
        private const float PinToBallDistance = 200f;
        private const float DropHeight = 18f;
        private const float BallHeight = 3f;
        private const int BallMode = 12;

        /// <summary>
        /// UpdateNaviMap: the steps the way spreads over from the ball's cell.
        /// </summary>
        private const int WaySteps = 40;

        private readonly GridFloor Floor;
        private readonly int[] ArrayStep;

        public SphedaCourse(GridFloor Floor)
        {
            this.Floor = Floor;
            ArrayStep = new int[Floor.Generator.GridWidth * Floor.Generator.GridHeight];
        }

        /// <summary>
        /// Starts the game, or returns false when the floor has no room for it.
        /// </summary>
        public bool SetUp(StoryEventSpheda Spheda, ActionMonsters Monsters, ActionTreasureBoxes TreasureBoxes, ActionRandomCircles RandomCircles, Vector3 PlayerPosition,
            int DungeonIndex, Random CourseRandom)
        {
            Vector3 PinPosition = Vector3.Zero;
            Vector3 BallPosition = Vector3.Zero;
            bool IsPinPlaced = false;
            for (int T = 0; T < PlaceTries && !IsPinPlaced; ++T)
            {
                IsPinPlaced = Monsters.SearchFlatPosition(Floor, out PinPosition) && TreasureBoxes.CheckArea(PinPosition, PinClearance)
                    && RandomCircles.CheckArea(PinPosition, PinClearance) && Vector3.Distance(PlayerPosition, PinPosition) >= PinClearance;
            }

            PinPosition.Y += PinHeight;
            bool IsBallPlaced = false;
            for (int T = 0; T < PlaceTries && !IsBallPlaced; ++T)
            {
                IsBallPlaced = Monsters.SearchFlatPosition(Floor, out BallPosition) && TreasureBoxes.CheckArea(BallPosition, BallClearance)
                    && Vector3.Distance(PinPosition, BallPosition) >= PinToBallDistance;
            }

            if (!IsPinPlaced || !IsBallPlaced)
            {
                return false;
            }

            Vector3 GroundPosition;
            CollisionTriangle GroundTriangle;
            Vector3 Drop = new Vector3(0f, DropHeight, 0f);
            if (Floor.Collision.GetSegmentHit(BallPosition + Drop, BallPosition - Drop, BallMode, out GroundPosition, out GroundTriangle))
            {
                BallPosition = GroundPosition;
            }

            BallPosition.Y += BallHeight;
            Spheda.Clear();
            Spheda.PinPosition = PinPosition;
            Spheda.BallPosition = BallPosition;
            Spheda.PinColor = CourseRandom.Next(StoryEventSpheda.ColorCount);
            Spheda.BallColor = CourseRandom.Next(StoryEventSpheda.ColorCount);
            Spheda.ShotCount = Math.Min(StoryEventSpheda.MaximumShotCount, GetShotCount(PinPosition, BallPosition, DungeonIndex));
            Spheda.IsPlaying = true;
            return true;
        }

        private int GetShotCount(Vector3 PinPosition, Vector3 BallPosition, int DungeonIndex)
        {
            float Distance = Vector3.Distance(PinPosition, BallPosition);
            if (DungeonIndex >= FirstOpenDungeon && DungeonIndex <= LastOpenDungeon)
            {
                return (int)(Distance / OpenShotDistance) + 1;
            }

            SpreadWay(BallPosition);
            int PinStep = 0;
            if (Floor.Generator.IsInside(Floor.GetColumn(PinPosition), Floor.GetRow(PinPosition)))
            {
                PinStep = ArrayStep[Floor.GetRow(PinPosition) * Floor.Generator.GridWidth + Floor.GetColumn(PinPosition)];
            }

            if (PinStep <= 0)
            {
                return (int)(Distance / StraightShotDistance) + 1;
            }

            float WayDistance = (WaySteps - PinStep) * (Floor.CellWidth + Floor.CellDepth) / 2f;
            return (int)(WayDistance / WayShotDistance) + 1;
        }

        /// <summary>
        /// UpdateNaviMap: the ball's cell is worth WaySteps and each cell next to one, without a wall between them, a step less.
        /// </summary>
        private void SpreadWay(Vector3 BallPosition)
        {
            int GridWidth = Floor.Generator.GridWidth;
            int GridHeight = Floor.Generator.GridHeight;
            Array.Clear(ArrayStep, 0, ArrayStep.Length);
            int BallColumn = Floor.GetColumn(BallPosition);
            int BallRow = Floor.GetRow(BallPosition);
            if (!Floor.Generator.IsInside(BallColumn, BallRow))
            {
                return;
            }

            ArrayStep[BallRow * GridWidth + BallColumn] = WaySteps;
            for (int Step = WaySteps; Step > 1; --Step)
            {
                for (int R = 0; R < GridHeight; ++R)
                {
                    for (int C = 0; C < GridWidth; ++C)
                    {
                        if (ArrayStep[R * GridWidth + C] == Step)
                        {
                            Spread(C, R, 0, -1, GridMapTemplate.WallNegativeZ, GridMapTemplate.WallPositiveZ);
                            Spread(C, R, 0, 1, GridMapTemplate.WallPositiveZ, GridMapTemplate.WallNegativeZ);
                            Spread(C, R, -1, 0, GridMapTemplate.WallNegativeX, GridMapTemplate.WallPositiveX);
                            Spread(C, R, 1, 0, GridMapTemplate.WallPositiveX, GridMapTemplate.WallNegativeX);
                        }
                    }
                }
            }
        }

        private void Spread(int Column, int Row, int ColumnMove, int RowMove, int LeftWall, int EnteredWall)
        {
            int NextColumn = Column + ColumnMove;
            int NextRow = Row + RowMove;
            if (!Floor.Generator.IsInside(NextColumn, NextRow) || Floor.Generator.GetCell(NextColumn, NextRow).Part < 0)
            {
                return;
            }

            if ((GetWalls(Column, Row) & LeftWall) != 0 || (GetWalls(NextColumn, NextRow) & EnteredWall) != 0)
            {
                return;
            }

            int NextIndex = NextRow * Floor.Generator.GridWidth + NextColumn;
            int NextStep = ArrayStep[Row * Floor.Generator.GridWidth + Column] - 1;
            if (ArrayStep[NextIndex] < NextStep)
            {
                ArrayStep[NextIndex] = NextStep;
            }
        }

        private int GetWalls(int Column, int Row)
        {
            GridMapTemplate PartTemplate = Floor.GetCellTemplate(Column, Row);
            if (PartTemplate == null)
            {
                return 0;
            }

            return PartTemplate.MoveFlag;
        }
    }
}
