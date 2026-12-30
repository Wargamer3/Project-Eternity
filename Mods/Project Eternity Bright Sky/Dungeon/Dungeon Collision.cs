using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Triangles of the placed map parts, sorted by grid cell, that characters walk on and slide along.
    /// They come from the game's own collision meshes (the PT_COLS and DRANS_COLS lines of the floor's cfg), not from the drawn models,
    /// which do not cover the same ground.
    /// A fixed map can also hold floor pieces, as Dran's floor does (CDranMapField): a piece carries characters until it is struck and falls.
    /// Every query names its mode, as the game's CheckHit does: a triangle whose ignore mask shares a bit with the mode lets it through.
    /// In the Divine Beast Cave the wall in front of the stair-down door only stops characters (mask 4), and some walls only stop monsters (mask 13).
    /// </summary>
    public class DungeonCollision
    {
        public const int NoPiece = 0;
        public const int MaximumPieceCount = 12;

        /// <summary>
        /// A piece starts at 3. A shot hitting it lowers it to 2, which starts its fall at 1, and it is gone at 0. It holds characters above 1.
        /// </summary>
        public const int PieceIntact = 3;
        public const int PieceStruck = 2;
        public const int PieceFalling = 1;
        public const int PieceGone = 0;

        /// <summary>
        /// Monsters and the camera query with mode 0, which no triangle lets through.
        /// </summary>
        public const int MonsterMode = 0;

        /// <summary>
        /// Toan moves with mode 1 (movechara's MoveCheck).
        /// </summary>
        public const int PlayerMode = 1;

        /// <summary>
        /// In a town every character moves and lands with mode 0 (EdMoveChara's MoveCheck, the ground under villagers and the edit cursor's
        /// GetFootPoly): the town grounds mark their triangles 1, which only the dungeons' players go through.
        /// </summary>
        public const int TownMode = 0;

        /// <summary>
        /// Shots and thrown items fly with mode 4 (CheckHit in shot_utils and btitem).
        /// </summary>
        public const int ShotMode = 4;

        private const int PushPassCount = 3;

        /// <summary>
        /// MoveCheck's heights over the feet: its rays and CheckWidth stand 4 up, the step probe starts 17 up.
        /// </summary>
        public const float MoveRayHeight = 4f;
        public const float StepProbeTop = 17f;
        public const float FootProbeDepth = 15f;
        public const float WidthRadius = 5f;

        /// <summary>
        /// Rising faster than this, the foot probe lands on nothing below the feet; slower, on ground down to 2 below.
        /// </summary>
        private const float RisingSpeed = 0.1f;
        private const float LandingDrop = 2f;

        /// <summary>
        /// A foot probe that meets nothing is tried once more a little aside.
        /// </summary>
        private const int FootProbeCount = 2;
        private const float FootProbeNudgeX = 0.01f;
        private const float FootProbeNudgeZ = 0.001f;

        private readonly List<CollisionTriangle>[] ArrayListCellTriangle;
        private readonly Dictionary<string, DungeonCollisionMesh> DicMesh;
        private readonly int[] ArrayPieceState;
        private readonly List<CollisionTriangle> ListFootTriangle;
        private readonly List<float> ListFootRate;
        private readonly float OriginX;
        private readonly float OriginZ;
        private readonly float CellSize;
        private readonly int ColumnCount;
        private readonly int RowCount;

        /// <summary>
        /// Dark Cloud 2's rays (mgIntersectionPoint_line_poly3) stop on both sides of a triangle: the floor of its church faces down.
        /// </summary>
        public bool IsGroundTwoSided;

        public DungeonCollision()
            : this(0f, 0f)
        {
        }

        /// <summary>
        /// The grid's first cell is centered on OriginX and OriginZ. A random floor starts at 0; a fixed map, built around 0, starts lower.
        /// The cells are a Dark Cloud floor's: 20 by 20 of 160.
        /// </summary>
        public DungeonCollision(float OriginX, float OriginZ)
            : this(OriginX, OriginZ, DungeonFloorLayout.CellSize, DungeonFloorLayout.GridSize, DungeonFloorLayout.GridSize)
        {
        }

        /// <summary>
        /// A grid of ColumnCount by RowCount cells of CellSize, its first cell centered on OriginX and OriginZ, such as a Dark Cloud 2 floor's
        /// cells of 320. Each query looks at the cell of its point and the eight around it, so a cell must be at least as wide as a query reaches.
        /// </summary>
        public DungeonCollision(float OriginX, float OriginZ, float CellSize, int ColumnCount, int RowCount)
        {
            this.OriginX = OriginX;
            this.OriginZ = OriginZ;
            this.CellSize = CellSize;
            this.ColumnCount = ColumnCount;
            this.RowCount = RowCount;
            ArrayListCellTriangle = new List<CollisionTriangle>[ColumnCount * RowCount];
            DicMesh = new Dictionary<string, DungeonCollisionMesh>();
            ArrayPieceState = new int[MaximumPieceCount + 1];
            ListFootTriangle = new List<CollisionTriangle>();
            ListFootRate = new List<float>();

            for (int C = 0; C < ArrayListCellTriangle.Length; ++C)
            {
                ArrayListCellTriangle[C] = new List<CollisionTriangle>();
            }

            for (int P = 0; P < ArrayPieceState.Length; ++P)
            {
                ArrayPieceState[P] = PieceIntact;
            }
        }

        /// <summary>
        /// Adds the triangles of one of the game's collision meshes, moved by the world matrix. A mesh placed many times is read once.
        /// </summary>
        public void AddCollisionMesh(string CollisionMeshPath, Matrix World)
        {
            AddTriangles(GetMesh(CollisionMeshPath), World, NoPiece);
        }

        /// <summary>
        /// Adds the collision mesh of a floor piece, counting pieces from 1 as the game's ground kinds do.
        /// </summary>
        public void AddPiece(int PieceNumber, string CollisionMeshPath, Matrix World)
        {
            AddTriangles(GetMesh(CollisionMeshPath), World, PieceNumber);
        }

        private DungeonCollisionMesh GetMesh(string CollisionMeshPath)
        {
            DungeonCollisionMesh Mesh;
            if (!DicMesh.TryGetValue(CollisionMeshPath, out Mesh))
            {
                Mesh = new DungeonCollisionMesh(CollisionMeshPath);
                DicMesh.Add(CollisionMeshPath, Mesh);
            }

            return Mesh;
        }

        /// <summary>
        /// Adds the triangles of a mesh to every cell each of them reaches.
        /// </summary>
        public void AddTriangles(DungeonCollisionMesh Mesh, Matrix World, int PieceNumber)
        {
            AddTriangles(Mesh, World, PieceNumber, new List<CollisionTriangle>());
        }

        /// <summary>
        /// Adds a mesh that can be taken away again, as a treasure box's: the box stops blocking once it is no longer used.
        /// Returns the triangles added, for RemoveTriangles.
        /// </summary>
        public List<CollisionTriangle> AddRemovableMesh(DungeonCollisionMesh Mesh, Matrix World)
        {
            List<CollisionTriangle> ListAddedTriangle = new List<CollisionTriangle>();
            AddTriangles(Mesh, World, NoPiece, ListAddedTriangle);
            return ListAddedTriangle;
        }

        public List<CollisionTriangle> AddRemovableMesh(string CollisionMeshPath, Matrix World)
        {
            List<CollisionTriangle> ListAddedTriangle = new List<CollisionTriangle>();
            AddTriangles(GetMesh(CollisionMeshPath), World, NoPiece, ListAddedTriangle);
            return ListAddedTriangle;
        }

        public void RemoveTriangles(List<CollisionTriangle> ListRemovedTriangle)
        {
            foreach (CollisionTriangle RemovedTriangle in ListRemovedTriangle)
            {
                int FirstColumn = Math.Max(0, GetColumn(RemovedTriangle.Bounds.Min.X));
                int LastColumn = Math.Min(ColumnCount - 1, GetColumn(RemovedTriangle.Bounds.Max.X));
                int FirstRow = Math.Max(0, GetRow(RemovedTriangle.Bounds.Min.Z));
                int LastRow = Math.Min(RowCount - 1, GetRow(RemovedTriangle.Bounds.Max.Z));

                for (int R = FirstRow; R <= LastRow; ++R)
                {
                    for (int C = FirstColumn; C <= LastColumn; ++C)
                    {
                        ArrayListCellTriangle[C + R * ColumnCount].Remove(RemovedTriangle);
                    }
                }
            }
        }

        private void AddTriangles(DungeonCollisionMesh Mesh, Matrix World, int PieceNumber, List<CollisionTriangle> ListAddedTriangle)
        {
            List<Vector3> ListPosition = Mesh.ListTrianglePosition;

            // A mirrored mesh (a scale of -1) keeps the outer side of its triangles, which the mirror turns inside out.
            int SecondCorner = 1;
            if (World.Determinant() < 0f)
            {
                SecondCorner = 2;
            }

            for (int T = 0; T < Mesh.ListTriangleIgnoreMask.Count; ++T)
            {
                CollisionTriangle NewTriangle = new CollisionTriangle(Vector3.Transform(ListPosition[T * 3], World),
                    Vector3.Transform(ListPosition[T * 3 + SecondCorner], World), Vector3.Transform(ListPosition[T * 3 + 3 - SecondCorner], World), PieceNumber, Mesh.ListTriangleIgnoreMask[T], Mesh.ListTriangleFootSound[T],
                    Mesh.ListTriangleGroundKind[T]);

                if (NewTriangle.IsDegenerate)
                {
                    continue;
                }

                ListAddedTriangle.Add(NewTriangle);
                int FirstColumn = Math.Max(0, GetColumn(NewTriangle.Bounds.Min.X));
                int LastColumn = Math.Min(ColumnCount - 1, GetColumn(NewTriangle.Bounds.Max.X));
                int FirstRow = Math.Max(0, GetRow(NewTriangle.Bounds.Min.Z));
                int LastRow = Math.Min(RowCount - 1, GetRow(NewTriangle.Bounds.Max.Z));

                for (int R = FirstRow; R <= LastRow; ++R)
                {
                    for (int C = FirstColumn; C <= LastColumn; ++C)
                    {
                        ArrayListCellTriangle[C + R * ColumnCount].Add(NewTriangle);
                    }
                }
            }
        }

        public int GetPieceState(int PieceNumber)
        {
            return ArrayPieceState[PieceNumber];
        }

        public void SetPieceState(int PieceNumber, int State)
        {
            ArrayPieceState[PieceNumber] = State;
        }

        /// <summary>
        /// A shot hitting a piece (checkCollision): an intact piece is struck, and a piece already struck or falling stays as it is.
        /// </summary>
        public void StrikePiece(int PieceNumber)
        {
            if (PieceNumber > NoPiece && PieceNumber <= MaximumPieceCount && ArrayPieceState[PieceNumber] >= PieceStruck)
            {
                --ArrayPieceState[PieceNumber];
            }
        }

        /// <summary>
        /// A triangle stops a query unless its ignore mask lets the mode through. A piece's triangle only stops it while the piece holds.
        /// </summary>
        private bool IsSolid(CollisionTriangle ActiveTriangle, int Mode)
        {
            if ((ActiveTriangle.IgnoreMask & Mode) != 0)
            {
                return false;
            }

            return ActiveTriangle.PieceNumber == NoPiece || ArrayPieceState[ActiveTriangle.PieceNumber] > PieceFalling;
        }

        /// <summary>
        /// Highest ground under a point, no higher than StepHeight above it.
        /// </summary>
        public bool GetGroundHeight(Vector3 Position, float StepHeight, int Mode, out float GroundHeight)
        {
            CollisionTriangle Ground = GetGroundTriangle(Position, StepHeight, Mode, out GroundHeight);
            return Ground != null;
        }

        /// <summary>
        /// The step sounds of the highest ground under a point, no higher than StepHeight above it, or -1 without ground.
        /// </summary>
        public int GetGroundFootSound(Vector3 Position, float StepHeight, int Mode)
        {
            float GroundHeight;
            CollisionTriangle Ground = GetGroundTriangle(Position, StepHeight, Mode, out GroundHeight);
            if (Ground == null)
            {
                return -1;
            }

            return Ground.FootSound;
        }

        /// <summary>
        /// What the ground under a point is made of (the landing polygon's ground_kind), or -1 with no ground.
        /// </summary>
        public int GetGroundKind(Vector3 Position, float StepHeight, int Mode)
        {
            float GroundHeight;
            CollisionTriangle Ground = GetGroundTriangle(Position, StepHeight, Mode, out GroundHeight);
            if (Ground == null)
            {
                return -1;
            }

            return Ground.GroundKind;
        }

        private CollisionTriangle GetGroundTriangle(Vector3 Position, float StepHeight, int Mode, out float GroundHeight)
        {
            GroundHeight = float.MinValue;
            CollisionTriangle Ground = null;
            int Column = GetColumn(Position.X);
            int Row = GetRow(Position.Z);

            for (int R = Row - 1; R <= Row + 1; ++R)
            {
                for (int C = Column - 1; C <= Column + 1; ++C)
                {
                    if (!IsInside(C, R))
                    {
                        continue;
                    }

                    foreach (CollisionTriangle ActiveTriangle in ArrayListCellTriangle[C + R * ColumnCount])
                    {
                        float TriangleHeight;
                        if (ActiveTriangle.IsGround && (IsGroundTwoSided || ActiveTriangle.Normal.Y > 0f) && IsSolid(ActiveTriangle, Mode) && ActiveTriangle.GetHeightAt(Position.X, Position.Z, out TriangleHeight)
                            && TriangleHeight <= Position.Y + StepHeight && TriangleHeight > GroundHeight)
                        {
                            GroundHeight = TriangleHeight;
                            Ground = ActiveTriangle;
                        }
                    }
                }
            }

            return Ground;
        }

        /// <summary>
        /// Moves a standing cylinder out of the walls around it, sideways only.
        /// </summary>
        public Vector3 PushOutOfWalls(Vector3 Position, float Radius, float Height, int Mode)
        {
            float LowestCheck = Position.Y + Height * 0.25f;
            float HighestCheck = Position.Y + Height * 0.75f;

            for (int P = 0; P < PushPassCount; ++P)
            {
                int Column = GetColumn(Position.X);
                int Row = GetRow(Position.Z);

                for (int R = Row - 1; R <= Row + 1; ++R)
                {
                    for (int C = Column - 1; C <= Column + 1; ++C)
                    {
                        if (!IsInside(C, R))
                        {
                            continue;
                        }

                        foreach (CollisionTriangle ActiveTriangle in ArrayListCellTriangle[C + R * ColumnCount])
                        {
                            if (ActiveTriangle.IsGround || !IsSolid(ActiveTriangle, Mode) || ActiveTriangle.Bounds.Max.Y < LowestCheck || ActiveTriangle.Bounds.Min.Y > HighestCheck)
                            {
                                continue;
                            }

                            if (ActiveTriangle.Bounds.Max.X < Position.X - Radius || ActiveTriangle.Bounds.Min.X > Position.X + Radius
                                || ActiveTriangle.Bounds.Max.Z < Position.Z - Radius || ActiveTriangle.Bounds.Min.Z > Position.Z + Radius)
                            {
                                continue;
                            }

                            Position = PushOutOfTriangle(ActiveTriangle, Position, Radius, MathHelper.Clamp(ActiveTriangle.Bounds.Min.Y, LowestCheck, HighestCheck));
                            Position = PushOutOfTriangle(ActiveTriangle, Position, Radius, MathHelper.Clamp(ActiveTriangle.Bounds.Max.Y, LowestCheck, HighestCheck));
                        }
                    }
                }
            }

            return Position;
        }

        private static Vector3 PushOutOfTriangle(CollisionTriangle ActiveTriangle, Vector3 Position, float Radius, float CheckHeight)
        {
            Vector3 CheckPoint = new Vector3(Position.X, CheckHeight, Position.Z);
            Vector3 ClosestPoint = ActiveTriangle.GetClosestPoint(CheckPoint);
            Vector2 Away = new Vector2(CheckPoint.X - ClosestPoint.X, CheckPoint.Z - ClosestPoint.Z);
            float Distance = Away.Length();

            if (Distance >= Radius || Math.Abs(ClosestPoint.Y - CheckHeight) > Radius)
            {
                return Position;
            }

            if (Distance < 0.001f)
            {
                Away = new Vector2(ActiveTriangle.Normal.X, ActiveTriangle.Normal.Z);
                if (Away.LengthSquared() < 0.000001f)
                {
                    return Position;
                }

                Away.Normalize();
            }
            else
            {
                Away /= Distance;
            }

            float Push = Radius - Distance;
            return new Vector3(Position.X + Away.X * Push, Position.Y, Position.Z + Away.Y * Push);
        }

        /// <summary>
        /// MoveCheck (gameutil.cpp), how the game moves the controlled member each tick by Velocity (y up), with no sliding along walls:
        /// - At the spot ahead, a ray from 17 above the feet down to 4 (plus the rise) stops the step if it meets anything, so a ledge, a step or
        ///   a ceiling higher than 4 blocks the way. Retail moves that spot along z by the x speed, not the z speed.
        /// - A ray from 4 above the feet along the velocity: a wall it meets cancels the whole move; ground it meets (a slope) ends it there.
        /// - The foot probe goes 15 down from the end of that ray. The character lands on what it finds when it is higher than the feet moved
        ///   by twice the fall, less 2 while not rising faster than 0.1; else it goes where the ray ended, and falls.
        /// - CheckWidth, 4 above where it ends, keeps it 5 from the walls around.
        /// The game takes the first polygon of its list a ray meets; the triangles here are not in its order, so the nearest is taken.
        /// </summary>
        public void MoveCheck(Vector3 Position, Vector3 Velocity, int Mode, DungeonMoveInfo Info)
        {
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            Info.Position = Position;
            Info.IsGroundFound = false;
            Info.IsLanded = false;
            Info.FootSound = 0;
            Info.GroundKind = 0;

            Vector3 StepTop = new Vector3(Position.X + Velocity.X, Position.Y + StepProbeTop, Position.Z + Velocity.X);
            Vector3 StepBottom = new Vector3(StepTop.X, Position.Y + MoveRayHeight + Velocity.Y, StepTop.Z);
            if (GetSegmentHit(StepTop, StepBottom, Mode, out HitPoint, out HitTriangle))
            {
                Velocity.X = 0f;
                Velocity.Z = 0f;
            }

            Vector3 From = Position + new Vector3(0f, MoveRayHeight, 0f);
            Vector3 To = From + Velocity;
            Info.IsSurfaceHit = GetSegmentHit(From, To, Mode, out HitPoint, out HitTriangle);
            if (!Info.IsSurfaceHit)
            {
                From = To;
                To = From - new Vector3(0f, MoveRayHeight, 0f);
            }
            else if (!HitTriangle.IsGround)
            {
                To = Position;
            }
            else
            {
                From = HitPoint + new Vector3(0f, MoveRayHeight, 0f);
                To = HitPoint;
            }

            float Drop = 0f;
            if (Velocity.Y <= RisingSpeed)
            {
                Drop = LandingDrop;
            }

            Vector3 Probe = From;
            for (int P = 0; P < FootProbeCount; ++P)
            {
                int FootSound;
                int GroundKind;
                if (GetFootHit(Probe, FootProbeDepth, Mode, out HitPoint, out FootSound, out GroundKind))
                {
                    Info.IsGroundFound = true;
                    Info.GroundPoint = HitPoint;
                    Info.GroundLevel = Math.Abs(ListFootTriangle[0].Normal.Y);
                    Info.FootSound = FootSound;
                    Info.GroundKind = GroundKind;
                    Info.IsLanded = HitPoint.Y > From.Y + Velocity.Y - MoveRayHeight - Drop;
                    break;
                }

                Probe.X += FootProbeNudgeX;
                Probe.Z += FootProbeNudgeZ;
            }

            if (Info.IsLanded)
            {
                Info.Position = Info.GroundPoint;
            }
            else
            {
                Info.Position = To;
            }

            Vector3 Widened;
            if (CheckWidth(Info.Position + new Vector3(0f, MoveRayHeight, 0f), WidthRadius, Mode, out Widened))
            {
                Info.Position.X = Widened.X;
                Info.Position.Z = Widened.Z;
            }
        }

        /// <summary>
        /// CheckWidth: Center is moved out of the walls around it by four pairs of opposite rays, each pair from where the last left it: the two
        /// diagonals of Radius / sqrt(2) on x and z, then Radius along x, then along z. A wall one ray of a pair meets keeps Center a ray's reach
        /// from where it met it; walls both meet put Center halfway between. Returns whether any wall was met.
        /// </summary>
        public bool CheckWidth(Vector3 Center, float Radius, int Mode, out Vector3 Widened)
        {
            float Step = Radius / (float)Math.Sqrt(2.0);
            Widened = Center;
            bool IsHit = WidenPass(ref Widened, new Vector3(Step, 0f, Step), Mode);
            IsHit |= WidenPass(ref Widened, new Vector3(Step, 0f, -Step), Mode);
            IsHit |= WidenPass(ref Widened, new Vector3(Radius, 0f, 0f), Mode);
            IsHit |= WidenPass(ref Widened, new Vector3(0f, 0f, Radius), Mode);
            return IsHit;
        }

        private bool WidenPass(ref Vector3 Center, Vector3 Reach, int Mode)
        {
            Vector3 PlusHit;
            Vector3 MinusHit;
            bool IsPlusHit = GetWallHit(Center, Center + Reach, Mode, out PlusHit);
            bool IsMinusHit = GetWallHit(Center, Center - Reach, Mode, out MinusHit);
            Vector3 Target = Center;
            if (IsPlusHit && IsMinusHit)
            {
                Target = (PlusHit + MinusHit) * 0.5f;
            }
            else if (IsPlusHit)
            {
                Target = PlusHit - Reach;
            }
            else if (IsMinusHit)
            {
                Target = MinusHit + Reach;
            }

            if (Reach.X != 0f)
            {
                Center.X = Target.X;
            }

            if (Reach.Z != 0f)
            {
                Center.Z = Target.Z;
            }

            return IsPlusHit || IsMinusHit;
        }

        private bool GetWallHit(Vector3 From, Vector3 To, int Mode, out Vector3 HitPoint)
        {
            CollisionTriangle HitTriangle;
            return GetSegmentHit(From, To, Mode, out HitPoint, out HitTriangle) && !HitTriangle.IsGround;
        }

        /// <summary>
        /// CheckHit: where the segment From-To first meets a triangle the mode does not go through, ground and walls alike, either face, its ends
        /// included. Returns false when it meets none.
        /// </summary>
        public bool GetSegmentHit(Vector3 From, Vector3 To, int Mode, out Vector3 HitPoint, out CollisionTriangle HitTriangle)
        {
            HitPoint = To;
            HitTriangle = null;
            Vector3 Line = To - From;
            Vector3 LineMin = Vector3.Min(From, To);
            Vector3 LineMax = Vector3.Max(From, To);
            float ClosestRate = float.MaxValue;
            int FirstColumn = Math.Max(0, GetColumn(LineMin.X));
            int LastColumn = Math.Min(ColumnCount - 1, GetColumn(LineMax.X));
            int FirstRow = Math.Max(0, GetRow(LineMin.Z));
            int LastRow = Math.Min(RowCount - 1, GetRow(LineMax.Z));

            for (int R = FirstRow; R <= LastRow; ++R)
            {
                for (int C = FirstColumn; C <= LastColumn; ++C)
                {
                    foreach (CollisionTriangle ActiveTriangle in ArrayListCellTriangle[C + R * ColumnCount])
                    {
                        if (!IsSolid(ActiveTriangle, Mode) || ActiveTriangle.Bounds.Max.X < LineMin.X || ActiveTriangle.Bounds.Max.Y < LineMin.Y
                            || ActiveTriangle.Bounds.Max.Z < LineMin.Z || ActiveTriangle.Bounds.Min.X > LineMax.X || ActiveTriangle.Bounds.Min.Y > LineMax.Y
                            || ActiveTriangle.Bounds.Min.Z > LineMax.Z)
                        {
                            continue;
                        }

                        float Rate = GetRayTriangleDistance(From, Line, ActiveTriangle);
                        if (Rate >= 0f && Rate <= 1f && Rate < ClosestRate)
                        {
                            ClosestRate = Rate;
                            HitTriangle = ActiveTriangle;
                        }
                    }
                }
            }

            if (HitTriangle == null)
            {
                return false;
            }

            HitPoint = From + Line * ClosestRate;
            return true;
        }

        /// <summary>
        /// GetFootPoly: the nearest triangle a segment from Position Depth straight down meets, any slope, with the first step sounds and ground
        /// kind other than 0 among all it meets, nearest first.
        /// </summary>
        public bool GetFootHit(Vector3 Position, float Depth, int Mode, out Vector3 HitPoint, out int FootSound, out int GroundKind)
        {
            HitPoint = Position;
            FootSound = 0;
            GroundKind = 0;
            ListFootTriangle.Clear();
            ListFootRate.Clear();
            Vector3 Line = new Vector3(0f, -Depth, 0f);
            int Column = GetColumn(Position.X);
            int Row = GetRow(Position.Z);
            if (!IsInside(Column, Row))
            {
                return false;
            }

            foreach (CollisionTriangle ActiveTriangle in ArrayListCellTriangle[Column + Row * ColumnCount])
            {
                if (!IsSolid(ActiveTriangle, Mode) || Position.X < ActiveTriangle.Bounds.Min.X || Position.X > ActiveTriangle.Bounds.Max.X
                    || Position.Z < ActiveTriangle.Bounds.Min.Z || Position.Z > ActiveTriangle.Bounds.Max.Z)
                {
                    continue;
                }

                float Rate = GetRayTriangleDistance(Position, Line, ActiveTriangle);
                if (Rate < 0f || Rate > 1f)
                {
                    continue;
                }

                int Index = 0;
                while (Index < ListFootRate.Count && ListFootRate[Index] <= Rate)
                {
                    ++Index;
                }

                ListFootRate.Insert(Index, Rate);
                ListFootTriangle.Insert(Index, ActiveTriangle);
            }

            if (ListFootTriangle.Count == 0)
            {
                return false;
            }

            HitPoint = Position + Line * ListFootRate[0];
            foreach (CollisionTriangle ActiveTriangle in ListFootTriangle)
            {
                if (FootSound == 0)
                {
                    FootSound = ActiveTriangle.FootSound;
                }

                if (GroundKind == 0)
                {
                    GroundKind = ActiveTriangle.GroundKind;
                }
            }

            return true;
        }

        /// <summary>
        /// Every triangle whose bounds meet Box, each once, as the game's PickUpNearPoly gathers the polygons between the camera and what it
        /// looks at. ListTriangle is emptied first.
        /// </summary>
        public void GetTrianglesInBox(BoundingBox Box, List<CollisionTriangle> ListTriangle)
        {
            ListTriangle.Clear();
            int FirstColumn = Math.Max(0, GetColumn(Box.Min.X));
            int LastColumn = Math.Min(ColumnCount - 1, GetColumn(Box.Max.X));
            int FirstRow = Math.Max(0, GetRow(Box.Min.Z));
            int LastRow = Math.Min(RowCount - 1, GetRow(Box.Max.Z));

            for (int R = FirstRow; R <= LastRow; ++R)
            {
                for (int C = FirstColumn; C <= LastColumn; ++C)
                {
                    foreach (CollisionTriangle ActiveTriangle in ArrayListCellTriangle[C + R * ColumnCount])
                    {
                        // A triangle reaching over several cells is listed in each of them.
                        if (ActiveTriangle.Bounds.Intersects(Box) && !ListTriangle.Contains(ActiveTriangle))
                        {
                            ListTriangle.Add(ActiveTriangle);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Distance along a ray to the first wall it meets, or MaximumDistance. Ground under the ray is ignored.
        /// </summary>
        public float GetWallDistance(Vector3 Origin, Vector3 Direction, float MaximumDistance, int Mode)
        {
            int PieceNumber;
            Vector3 HitNormal;
            return GetSurfaceDistance(Origin, Direction, MaximumDistance, false, Mode, out PieceNumber, out HitNormal);
        }

        /// <summary>
        /// Where a move from Start by Movement first meets the floor, a wall or the ground, as the game's CheckHit finds it for a shot,
        /// with the floor piece it met or NoPiece and the unit normal of the triangle it met, turned to face the move since the meshes do not
        /// wind every triangle the same way. Returns false when the move is clear.
        /// </summary>
        public bool GetSurfaceHit(Vector3 Start, Vector3 Movement, int Mode, out Vector3 HitPosition, out int PieceNumber, out Vector3 HitNormal)
        {
            HitPosition = Start;
            PieceNumber = NoPiece;
            HitNormal = Vector3.Up;
            float Length = Movement.Length();
            if (Length <= 0f)
            {
                return false;
            }

            Vector3 Direction = Movement / Length;
            float HitDistance = GetSurfaceDistance(Start, Direction, Length, true, Mode, out PieceNumber, out HitNormal);
            if (HitDistance >= Length)
            {
                PieceNumber = NoPiece;
                return false;
            }

            HitPosition = Start + Direction * HitDistance;
            return true;
        }

        private float GetSurfaceDistance(Vector3 Origin, Vector3 Direction, float MaximumDistance, bool IsGroundIncluded, int Mode, out int PieceNumber,
            out Vector3 HitNormal)
        {
            PieceNumber = NoPiece;
            HitNormal = Vector3.Up;
            float ClosestDistance = MaximumDistance;
            Vector3 End = Origin + Direction * MaximumDistance;
            int FirstColumn = Math.Max(0, GetColumn(Math.Min(Origin.X, End.X)));
            int LastColumn = Math.Min(ColumnCount - 1, GetColumn(Math.Max(Origin.X, End.X)));
            int FirstRow = Math.Max(0, GetRow(Math.Min(Origin.Z, End.Z)));
            int LastRow = Math.Min(RowCount - 1, GetRow(Math.Max(Origin.Z, End.Z)));

            for (int R = FirstRow; R <= LastRow; ++R)
            {
                for (int C = FirstColumn; C <= LastColumn; ++C)
                {
                    foreach (CollisionTriangle ActiveTriangle in ArrayListCellTriangle[C + R * ColumnCount])
                    {
                        if ((ActiveTriangle.IsGround && !IsGroundIncluded) || !IsSolid(ActiveTriangle, Mode))
                        {
                            continue;
                        }

                        float HitDistance = GetRayTriangleDistance(Origin, Direction, ActiveTriangle);
                        if (HitDistance >= 0f && HitDistance < ClosestDistance)
                        {
                            ClosestDistance = HitDistance;
                            PieceNumber = ActiveTriangle.PieceNumber;
                            HitNormal = ActiveTriangle.Normal;
                            if (Vector3.Dot(HitNormal, Direction) > 0f)
                            {
                                HitNormal = -HitNormal;
                            }
                        }
                    }
                }
            }

            return ClosestDistance;
        }

        /// <summary>
        /// Möller-Trumbore ray and triangle intersection, both faces. Returns -1 when the ray misses.
        /// </summary>
        private static float GetRayTriangleDistance(Vector3 Origin, Vector3 Direction, CollisionTriangle ActiveTriangle)
        {
            Vector3 Edge1 = ActiveTriangle.B - ActiveTriangle.A;
            Vector3 Edge2 = ActiveTriangle.C - ActiveTriangle.A;
            Vector3 P = Vector3.Cross(Direction, Edge2);
            float Determinant = Vector3.Dot(Edge1, P);

            if (Math.Abs(Determinant) < 0.000001f)
            {
                return -1f;
            }

            float InverseDeterminant = 1f / Determinant;
            Vector3 T = Origin - ActiveTriangle.A;
            float U = Vector3.Dot(T, P) * InverseDeterminant;
            if (U < 0f || U > 1f)
            {
                return -1f;
            }

            Vector3 Q = Vector3.Cross(T, Edge1);
            float V = Vector3.Dot(Direction, Q) * InverseDeterminant;
            if (V < 0f || U + V > 1f)
            {
                return -1f;
            }

            return Vector3.Dot(Edge2, Q) * InverseDeterminant;
        }

        private bool IsInside(int Column, int Row)
        {
            return Column >= 0 && Column < ColumnCount && Row >= 0 && Row < RowCount;
        }

        public int GetColumn(float X)
        {
            return (int)Math.Floor((X - OriginX) / CellSize + 0.5f);
        }

        public int GetRow(float Z)
        {
            return (int)Math.Floor((Z - OriginZ) / CellSize + 0.5f);
        }
    }
}
