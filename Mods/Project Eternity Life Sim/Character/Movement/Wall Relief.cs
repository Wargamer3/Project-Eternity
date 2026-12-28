using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a wall looks like in front of a climber: how far out what is drawn of it comes at each place, and the edges a hand can hold. The solids of a wall are flat boxes, but its
    // beams, its sills and its stones are in its model.
    public sealed class WallRelief
    {
        // How far it is known to each side of its place, and from its place up.
        private const float HalfWidth = 44f;
        private const float Height = 160f;
        private const float ColumnWidth = 1f;
        private const float RowHeight = .5f;
        private const int Columns = 88;
        private const int Rows = 320;
        // What is farther than this behind its face, or ahead of it, isn't a part of the wall.
        private const float DeepestFace = 16f;
        private const float FarthestFace = 48f;
        // How far a piece can be from its place and still show in it.
        private const float PieceReach = 2f * PracticeMath.UnitsPerMeter;
        // An edge juts out at least this much from what is above it, and leaves room for the fingers that far up. The walls of the houses are thinner than their models: so are their beams.
        private const float ShallowestEdge = .0095f * PracticeMath.UnitsPerMeter;
        private const int EdgeRows = 3;
        private const int FingerRows = 7;
        // Where the arm of a hand that holds an edge is, under it, and how much farther out than the edge the wall can be there for the fingers to still get to it.
        private const float ArmSide = .05f * PracticeMath.UnitsPerMeter;
        private const float ArmHeight = .3f * PracticeMath.UnitsPerMeter;
        private const float LongestWallOut = .09f * PracticeMath.UnitsPerMeter;
        // How far behind the edge the fingers go on its top, and how much it can rise there for them to hold it.
        private const float FingerDepth = .08f * PracticeMath.UnitsPerMeter;
        private const float EasiestTop = .12f * PracticeMath.UnitsPerMeter;
        private const float SteepestTop = .2f * PracticeMath.UnitsPerMeter;
        // The top of a bump of a rock goes back at least that much over so many rows, without a step.
        private const float ShallowestBump = .015f * PracticeMath.UnitsPerMeter;
        private const float SharpestBump = .011f * PracticeMath.UnitsPerMeter;
        private const int BumpRows = 8;
        // How far back the steepest roof a body stands on goes for each unit up, and how uneven its tiles are.
        private const float SteepestRoof = .7f;
        private const float RoofUnevenness = .14f * PracticeMath.UnitsPerMeter;
        // The columns an edge goes on for, to each side of a hand.
        private const int EdgeSideColumns = 1;

        // On its face, at the bottom of what it shows, on the map.
        public Vector3 Place { get; private set; }
        // Away from the wall, on the map.
        public readonly Vector3 Normal;
        // How far out of its place what is drawn comes, by row then column. Negative infinity where there is nothing.
        private readonly float[] ArrayDepth;

        public WallRelief(PlayerCharacter Character, Vector3 Place, Vector3 Normal)
        {
            this.Place = Place;
            this.Normal = Normal;
            ArrayDepth = new float[Rows * Columns];
            Array.Fill(ArrayDepth, float.NegativeInfinity);
            foreach (PieceGroup NearGroup in GetNearGroups(Character, Place))
            {
                DrawGroup(NearGroup);
            }
        }

        // Starts reading the models around the place in the background. True once they have all been read.
        public static bool HasReadModels(PlayerCharacter Character, Vector3 Place)
        {
            bool HasReadAll = true;
            foreach (PieceGroup NearGroup in GetNearGroups(Character, Place))
            {
                foreach (BuildingItem NearBuilding in NearGroup.Buildings)
                {
                    if (IsNear(NearBuilding, NearGroup.Shift, Place) && !ModelFaces.HasRead(NearBuilding.Model))
                    {
                        HasReadAll = false;
                    }
                }

                foreach (FurnitureItem NearFurniture in NearGroup.Furniture)
                {
                    if (NearFurniture.BlocksBody() && IsNear(NearFurniture, NearGroup.Shift, Place) && !ModelFaces.HasRead(NearFurniture.Model))
                    {
                        HasReadAll = false;
                    }
                }
            }

            return HasReadAll;
        }

        public void Rebase(Vector3 Offset)
        {
            Place += Offset;
        }

        // To the left of a body that faces the wall.
        public Vector3 GetLeft()
        {
            return new Vector3(-Normal.Y, Normal.X, 0f);
        }

        // How far to the left of its place a point is.
        public float GetAlong(Vector3 Point)
        {
            return Vector3.Dot(Point - Place, GetLeft());
        }

        // Whether it shows the wall around the point, as far as a climber looks from there.
        public bool Covers(Vector3 Point, float LongestAlong, float LongestUp, float LongestDown)
        {
            float Along = Math.Abs(GetAlong(Point));
            float Up = Point.Z - Place.Z;
            return Along + LongestAlong <= HalfWidth && Up - LongestDown >= 0f && Up + LongestUp <= Height;
        }

        // How far out of its place the wall comes in front of the point. Negative infinity where there is no wall.
        public float GetDepth(Vector3 Point)
        {
            return GetDepth(GetRow(Point), GetColumn(Point));
        }

        // The edge nearest to the point, within that reach to each side of it and up and down. Null when there is none.
        public WallGrip FindGrip(Vector3 Point, float ReachAlong, float ReachUp)
        {
            return FindNearest(Point, ReachAlong, ReachUp, false);
        }

        // The bump of a rock nearest to the point, that a hand holds from above.
        public WallGrip FindBump(Vector3 Point, float ReachAlong, float ReachUp)
        {
            return FindNearest(Point, ReachAlong, ReachUp, true);
        }

        private WallGrip FindNearest(Vector3 Point, float ReachAlong, float ReachUp, bool IsBump)
        {
            int MiddleRow = GetRow(Point);
            int MiddleColumn = GetColumn(Point);
            int ReachColumns = Convert.ToInt32(ReachAlong / ColumnWidth);
            int ReachRows = Convert.ToInt32(ReachUp / RowHeight);
            float NearestDistance = float.MaxValue;
            int NearestRow = 0;
            int NearestColumn = 0;
            for (int R = MiddleRow - ReachRows; R <= MiddleRow + ReachRows; R++)
            {
                for (int C = MiddleColumn - ReachColumns; C <= MiddleColumn + ReachColumns; C++)
                {
                    float Aside = (C - MiddleColumn) * ColumnWidth;
                    float Up = (R - MiddleRow) * RowHeight;
                    float Distance = Aside * Aside + Up * Up;
                    if (Distance < NearestDistance && ((IsBump && IsHeldBump(R, C)) || (!IsBump && IsHeldEdge(R, C))))
                    {
                        NearestDistance = Distance;
                        NearestRow = R;
                        NearestColumn = C;
                    }
                }
            }

            if (NearestDistance == float.MaxValue)
            {
                return null;
            }

            Vector3 EdgePlace = GetPoint(NearestRow, NearestColumn);
            float WallOut = GetFarthest(EdgePlace, ArmSide, EdgePlace.Z - ArmHeight, EdgePlace.Z) - GetDepth(NearestRow, NearestColumn);
            WallOut = MathHelper.Clamp(WallOut, 0f, LongestWallOut);
            if (IsBump)
            {
                return new WallGrip(EdgePlace, 0f, 0f, WallOut);
            }

            float TopRise = GetTopRise(NearestRow, NearestColumn);
            float FingerRoom = MathHelper.Clamp((SteepestTop - TopRise) / (SteepestTop - EasiestTop), 0f, 1f);
            return new WallGrip(EdgePlace, FingerRoom, MathF.Atan(TopRise / FingerDepth), WallOut);
        }

        // How much higher than the edge its top is, as far behind it as the fingers go. The steepest one where the wall goes on up before that.
        private float GetTopRise(int Row, int Column)
        {
            float EdgeDepth = GetDepth(Row, Column);
            for (int R = 1; R * RowHeight < SteepestTop; R++)
            {
                if (GetDepth(Row + R, Column) <= EdgeDepth - FingerDepth)
                {
                    return (R - 1) * RowHeight;
                }
            }

            return SteepestTop;
        }

        // Whether nothing is drawn right above the edge, that high and that far behind it: a body has room to climb over it. A roof that goes back fast enough to stand on it is no obstacle.
        public bool IsOpenAbove(WallGrip Grip, float SideRoom, float UpRoom, float BackRoom)
        {
            int EdgeRow = GetRow(Grip.Place);
            int EdgeColumn = GetColumn(Grip.Place);
            int SideColumns = Convert.ToInt32(SideRoom / ColumnWidth);
            float EdgeDepth = Vector3.Dot(Grip.Place - Place, Normal);
            float DeepestDepth = EdgeDepth - BackRoom;
            int LastRow = Math.Min(Rows - 1, EdgeRow + Convert.ToInt32(UpRoom / RowHeight));
            for (int R = EdgeRow + EdgeRows; R <= LastRow; R++)
            {
                float RoofDepth = EdgeDepth - ((R - EdgeRow) * RowHeight - RoofUnevenness) * SteepestRoof;
                for (int C = EdgeColumn - SideColumns; C <= EdgeColumn + SideColumns; C++)
                {
                    if (GetDepth(R, C) > Math.Max(DeepestDepth, RoofDepth))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // How far out of its place the wall comes in front of the point, at the most, between two heights. Negative infinity where there is no wall.
        public float GetFarthest(Vector3 Point, float SideRoom, float LowestZ, float HighestZ)
        {
            float Farthest = float.NegativeInfinity;
            int MiddleColumn = GetColumn(Point);
            int SideColumns = Convert.ToInt32(SideRoom / ColumnWidth);
            int LastRow = GetRow(HighestZ);
            for (int R = GetRow(LowestZ); R <= LastRow; R++)
            {
                for (int C = MiddleColumn - SideColumns; C <= MiddleColumn + SideColumns; C++)
                {
                    Farthest = Math.Max(Farthest, GetDepth(R, C));
                }
            }

            return Farthest;
        }

        // What juts out from what is above it, with room for the fingers, for as wide as a hand.
        private bool IsHeldEdge(int Row, int Column)
        {
            for (int C = Column - EdgeSideColumns; C <= Column + EdgeSideColumns; C++)
            {
                if (!IsEdge(Row, C) && !IsEdge(Row - 1, C) && !IsEdge(Row + 1, C))
                {
                    return false;
                }
            }

            return IsEdge(Row, Column);
        }

        // The top of a rounded bump, for as wide as a hand.
        private bool IsHeldBump(int Row, int Column)
        {
            if (Row + BumpRows >= Rows)
            {
                return false;
            }

            for (int C = Column - EdgeSideColumns; C <= Column + EdgeSideColumns; C++)
            {
                float Depth = GetDepth(Row, C);
                for (int R = 1; R <= BumpRows; R++)
                {
                    if (GetDepth(Row + R - 1, C) - GetDepth(Row + R, C) >= SharpestBump)
                    {
                        return false;
                    }
                }

                if (float.IsNegativeInfinity(Depth) || Depth - GetDepth(Row + BumpRows, C) < ShallowestBump)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsEdge(int Row, int Column)
        {
            float Depth = GetDepth(Row, Column);
            // Over its last rows, what is above isn't known.
            if (float.IsNegativeInfinity(Depth) || Row + FingerRows >= Rows)
            {
                return false;
            }

            // The last row before the wall goes back.
            float NextDepth = GetDepth(Row + 1, Column);
            if (Depth - NextDepth < ShallowestEdge * .5f || GetDepth(Row - 1, Column) - Depth > ShallowestEdge * .5f)
            {
                return false;
            }

            for (int R = EdgeRows; R <= FingerRows; R++)
            {
                if (Depth - GetDepth(Row + R, Column) < ShallowestEdge)
                {
                    return false;
                }
            }

            return true;
        }

        private Vector3 GetPoint(int Row, int Column)
        {
            float Along = (Column + .5f) * ColumnWidth - HalfWidth;
            return Place + GetLeft() * Along + Normal * GetDepth(Row, Column) + new Vector3(0f, 0f, (Row + .5f) * RowHeight);
        }

        private float GetDepth(int Row, int Column)
        {
            if (Row < 0 || Row >= Rows || Column < 0 || Column >= Columns)
            {
                return float.NegativeInfinity;
            }

            return ArrayDepth[Row * Columns + Column];
        }

        private int GetRow(Vector3 Point)
        {
            return GetRow(Point.Z);
        }

        private int GetRow(float Z)
        {
            return Convert.ToInt32(MathF.Floor((Z - Place.Z) / RowHeight));
        }

        private int GetColumn(Vector3 Point)
        {
            return Convert.ToInt32(MathF.Floor((GetAlong(Point) + HalfWidth) / ColumnWidth));
        }

        private static List<PieceGroup> GetNearGroups(PlayerCharacter Character, Vector3 Place)
        {
            List<PieceGroup> ListGroup = new List<PieceGroup>();
            StructureWorld.Near(CombatFrame.FrameOf(Character), Place.X - PieceReach, Place.Y - PieceReach, Place.X + PieceReach, Place.Y + PieceReach, new List<Structure>(), ListGroup);
            return ListGroup;
        }

        private static bool IsNear(PlacedPiece Piece, Vector3 Shift, Vector3 Place)
        {
            if (Piece == null || string.IsNullOrEmpty(Piece.Model) || Piece.ModelMeters <= 0f)
            {
                return false;
            }

            Vector2 Offset = new Vector2(Piece.Position.X + Shift.X - Place.X, Piece.Position.Y + Shift.Y - Place.Y);
            float Reach = PieceReach + new Vector2(Piece.Width, Piece.Length).Length() * .5f;
            return Offset.LengthSquared() <= Reach * Reach;
        }

        private void DrawGroup(PieceGroup Group)
        {
            foreach (BuildingItem NearBuilding in Group.Buildings)
            {
                if (IsNear(NearBuilding, Group.Shift, Place) && !RoadTile.IsTile(NearBuilding) && ModelFaces.HasRead(NearBuilding.Model))
                {
                    bool IsOverhead = NearBuilding.Kind == BuildingKind.OverheadBeam;
                    Matrix ModelPose = PlacedBoxDraw.ModelPose(NearBuilding.Model, NearBuilding.ModelMeters, NearBuilding.ModelShift, NearBuilding.Body, Vector3.Zero, IsOverhead);
                    DrawModel(NearBuilding.Model, ModelPose, Group.Shift);
                }
            }

            foreach (FurnitureItem NearFurniture in Group.Furniture)
            {
                if (NearFurniture.BlocksBody() && IsNear(NearFurniture, Group.Shift, Place) && ModelFaces.HasRead(NearFurniture.Model))
                {
                    Matrix ModelPose = PlacedBoxDraw.ModelPose(NearFurniture.Model, NearFurniture.ModelMeters, NearFurniture.ModelShift, NearFurniture.VisibleBody(), Vector3.Zero, false);
                    DrawModel(NearFurniture.Model, ModelPose, Group.Shift);
                }
            }
        }

        private void DrawModel(string Model, Matrix ModelPose, Vector3 Shift)
        {
            // From the model to how far along, how high and how far out each corner is.
            Vector3 Left = GetLeft();
            Vector3 Offset = Shift - Place;
            Matrix WallView = new Matrix(Left.X, 0f, Normal.X, 0f, 0f, 1f, 0f, 0f, Left.Y, 0f, Normal.Y, 0f, Vector3.Dot(Offset, Left) + HalfWidth, Offset.Z, Vector3.Dot(Offset, Normal), 1f);
            Matrix ModelToWall = ModelPose * WallView;
            foreach (PieceTriangle Face in ModelFaces.GetFaces(Model))
            {
                DrawFace(Vector3.Transform(Face.A, ModelToWall), Vector3.Transform(Face.B, ModelToWall), Vector3.Transform(Face.C, ModelToWall));
            }
        }

        // Each place keeps what comes the farthest out.
        private void DrawFace(Vector3 First, Vector3 Second, Vector3 Third)
        {
            float LowestOut = Math.Min(First.Z, Math.Min(Second.Z, Third.Z));
            float HighestOut = Math.Max(First.Z, Math.Max(Second.Z, Third.Z));
            float Area = (Second.X - First.X) * (Third.Y - First.Y) - (Second.Y - First.Y) * (Third.X - First.X);
            if (HighestOut < -DeepestFace || LowestOut > FarthestFace || Math.Abs(Area) < .00001f)
            {
                return;
            }

            int FirstColumn = GetFirst(Math.Min(First.X, Math.Min(Second.X, Third.X)) / ColumnWidth);
            int LastColumn = GetLast(Math.Max(First.X, Math.Max(Second.X, Third.X)) / ColumnWidth, Columns);
            int FirstRow = GetFirst(Math.Min(First.Y, Math.Min(Second.Y, Third.Y)) / RowHeight);
            int LastRow = GetLast(Math.Max(First.Y, Math.Max(Second.Y, Third.Y)) / RowHeight, Rows);
            for (int R = FirstRow; R <= LastRow; R++)
            {
                float Up = (R + .5f) * RowHeight;
                for (int C = FirstColumn; C <= LastColumn; C++)
                {
                    float Along = (C + .5f) * ColumnWidth;
                    float SecondShare = ((Along - First.X) * (Third.Y - First.Y) - (Up - First.Y) * (Third.X - First.X)) / Area;
                    float ThirdShare = ((Second.X - First.X) * (Up - First.Y) - (Second.Y - First.Y) * (Along - First.X)) / Area;
                    if (SecondShare < -.0001f || ThirdShare < -.0001f || SecondShare + ThirdShare > 1.0001f)
                    {
                        continue;
                    }

                    float Out = First.Z + (Second.Z - First.Z) * SecondShare + (Third.Z - First.Z) * ThirdShare;
                    if (Out >= -DeepestFace && Out <= FarthestFace && Out > ArrayDepth[R * Columns + C])
                    {
                        ArrayDepth[R * Columns + C] = Out;
                    }
                }
            }
        }

        // The first and the last cell whose middle is between two places counted in cells.
        private static int GetFirst(float Lowest)
        {
            return Math.Max(0, Convert.ToInt32(MathF.Ceiling(Lowest - .5f)));
        }

        private static int GetLast(float Highest, int Count)
        {
            return Math.Min(Count - 1, Convert.ToInt32(MathF.Floor(Highest - .5f)));
        }
    }
}
