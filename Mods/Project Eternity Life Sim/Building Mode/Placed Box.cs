using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum BoxKind { SmallCube, Step, Long, DoorLeaf, Passable, }

    public enum BuildingKind { Wall, Door, Window, Floor, Stairs, Roof, Railing, Beam, OverheadBeam, FlimsyFloor, FlimsyWall }

    public readonly struct PieceTriangle
    {
        internal readonly Vector3 A;
        internal readonly Vector3 B;
        internal readonly Vector3 C;

        internal PieceTriangle(Vector3 A, Vector3 B, Vector3 C)
        {
            this.A = A;
            this.B = B;
            this.C = C;
        }

        internal float HeightAt(float X, float Y)
        {
            Vector3 AB = B - A;
            Vector3 AC = C - A;
            float Area = AB.X * AC.Y - AB.Y * AC.X;
            if (System.MathF.Abs(Area) < 0.00000001f)
            {
                return float.NegativeInfinity;
            }

            float U = ((X - A.X) * AC.Y - (Y - A.Y) * AC.X) / Area;
            float V = (AB.X * (Y - A.Y) - AB.Y * (X - A.X)) / Area;
            if (U < -0.0001f || V < -0.0001f || U + V > 1.0001f)
            {
                return float.NegativeInfinity;
            }

            return A.Z + AB.Z * U + AC.Z * V;
        }

        internal float HeightWithin(Vector2 Center, Vector2 Side, Vector2 Forward, Vector2 HalfSize, float Sign = 1f)
        {
            // The maximum of a triangle clipped to the footprint lies at one of the remaining vertices.
            System.Span<Vector3> Polygon = stackalloc Vector3[8];
            System.Span<Vector3> Scratch = stackalloc Vector3[8];
            Polygon[0] = FootprintPoint(A, Center, Side, Forward);
            Polygon[1] = FootprintPoint(B, Center, Side, Forward);
            Polygon[2] = FootprintPoint(C, Center, Side, Forward);

            int Count = ClipFootprint(Polygon, 3, Scratch, Vector2.UnitX, HalfSize.X);
            Count = ClipFootprint(Scratch, Count, Polygon, -Vector2.UnitX, HalfSize.X);
            Count = ClipFootprint(Polygon, Count, Scratch, Vector2.UnitY, HalfSize.Y);
            Count = ClipFootprint(Scratch, Count, Polygon, -Vector2.UnitY, HalfSize.Y);

            float Top = float.NegativeInfinity;
            for (int V = 0; V < Count; V++)
            {
                Top = System.MathF.Max(Top, Sign * Polygon[V].Z);
            }
            return Top;
        }

        static Vector3 FootprintPoint(Vector3 Point, Vector2 Center, Vector2 Side, Vector2 Forward)
        {
            Vector2 Offset = new Vector2(Point.X, Point.Y) - Center;
            return new Vector3(Vector2.Dot(Offset, Side), Vector2.Dot(Offset, Forward), Point.Z);
        }

        static int ClipFootprint(System.Span<Vector3> Polygon, int Count, System.Span<Vector3> Output, Vector2 Normal, float Limit)
        {
            if (Count == 0)
            {
                return 0;
            }

            Vector3 Previous = Polygon[Count - 1];
            float PreviousDistance = Previous.X * Normal.X + Previous.Y * Normal.Y - Limit;
            int Kept = 0;
            for (int V = 0; V < Count; V++)
            {
                Vector3 Current = Polygon[V];
                float Distance = Current.X * Normal.X + Current.Y * Normal.Y - Limit;
                if ((PreviousDistance <= 0f) != (Distance <= 0f))
                {
                    Output[Kept++] = Vector3.Lerp(Previous, Current, PreviousDistance / (PreviousDistance - Distance));
                }
                if (Distance <= 0f)
                {
                    Output[Kept++] = Current;
                }
                Previous = Current;
                PreviousDistance = Distance;
            }
            return Kept;
        }
    }

    public struct BoxVolume
    {
        public Vector3 Position;
        public float Width;
        public float Height;
        public float Length;
        public float Angle;
        public int Floor;
        // Tilt of the drawn model around the piece's center, for decorative pieces with full rotation. Pitch turns around the
        // width axis and roll around the length axis. Furniture collision read from the model follows it; the body box, footprint
        // and placement ignore it.
        public float Pitch;
        public float Roll;

        public bool HasTilt()
        {
            return Pitch != 0f || Roll != 0f;
        }

        // The tilt in the piece's local render frame before its heading: Y is up, X runs along the width and Z along the length.
        public Matrix GetModelTilt()
        {
            if (!HasTilt())
            {
                return Matrix.Identity;
            }

            Vector3 Center = new Vector3(0f, Height * 0.5f, 0f);
            return Matrix.CreateTranslation(-Center) * Matrix.CreateRotationZ(Roll) * Matrix.CreateRotationX(Pitch) * Matrix.CreateTranslation(Center);
        }

        public bool Contains(Vector3 Point)
        {
            float HalfW = Width * 0.5f;
            float HalfL = Length * 0.5f;
            if (System.Math.Abs(Point.X - Position.X) > HalfW)
            {
                return false;
            }

            if (System.Math.Abs(Point.Y - Position.Y) > HalfL)
            {
                return false;
            }

            return Point.Z >= Position.Z - 0.01f && Point.Z <= Position.Z + Height;
        }

        public bool FootprintContains(float X, float Y)
        {
            float Along;
            float Across;
            MapToLocal(X, Y, out Along, out Across);
            return System.Math.Abs(Along) <= Width * 0.5f && System.Math.Abs(Across) <= Length * 0.5f;
        }

        public bool FootprintOverlaps(BoxVolume Other)
        {
            float DX = Other.Position.X - Position.X;
            float DY = Other.Position.Y - Position.Y;
            if (!OverlapOn(this, Other, DX, DY, (float)System.Math.Cos(Angle), (float)System.Math.Sin(Angle)))
            {
                return false;
            }

            if (!OverlapOn(this, Other, DX, DY, -(float)System.Math.Sin(Angle), (float)System.Math.Cos(Angle)))
            {
                return false;
            }

            if (!OverlapOn(this, Other, DX, DY, (float)System.Math.Cos(Other.Angle), (float)System.Math.Sin(Other.Angle)))
            {
                return false;
            }

            return OverlapOn(this, Other, DX, DY, -(float)System.Math.Sin(Other.Angle), (float)System.Math.Cos(Other.Angle));
        }

        public void MapToLocal(float X, float Y, out float Along, out float Across)
        {
            float DX = X - Position.X;
            float DY = Y - Position.Y;
            float C = (float)System.Math.Cos(Angle);
            float S = (float)System.Math.Sin(Angle);
            Along = DX * C + DY * S;
            Across = -DX * S + DY * C;
        }

        static bool OverlapOn(BoxVolume A, BoxVolume B, float DX, float DY, float AxisX, float AxisY)
        {
            float Distance = System.Math.Abs(DX * AxisX + DY * AxisY);
            float Reach = ReachOn(A, AxisX, AxisY) + ReachOn(B, AxisX, AxisY) - 0.05f;
            return Distance <= Reach;
        }

        internal static float ReachOn(BoxVolume Box, float AxisX, float AxisY)
        {
            float C = (float)System.Math.Cos(Box.Angle);
            float S = (float)System.Math.Sin(Box.Angle);
            float Along = System.Math.Abs(C * AxisX + S * AxisY);
            float Across = System.Math.Abs(-S * AxisX + C * AxisY);
            return Box.Width * 0.5f * Along + Box.Length * 0.5f * Across;
        }

        public bool Hits(Vector3 From, Vector3 To)
        {
            float Low = System.Math.Min(From.Z, To.Z);
            float High = System.Math.Max(From.Z, To.Z);
            if (High < Position.Z - 0.01f || Low > Position.Z + Height)
            {
                return false;
            }

            float AX;
            float AY;
            float BX;
            float BY;
            MapToLocal(From.X, From.Y, out AX, out AY);
            MapToLocal(To.X, To.Y, out BX, out BY);
            return SegmentCrosses(AX, AY, BX, BY, -Width * 0.5f, -Length * 0.5f, Width * 0.5f, Length * 0.5f);
        }

        public bool Crosses(Vector3 A, Vector3 B, Vector3 C)
        {
            float HalfW = System.Math.Max(0.5f, Width * 0.5f - 0.75f);
            float HalfL = System.Math.Max(0.5f, Length * 0.5f - 0.75f);
            if (Holds(A, HalfW, HalfL) || Holds(B, HalfW, HalfL) || Holds(C, HalfW, HalfL))
            {
                return true;
            }

            Vector3 Middle = new Vector3((A.X + B.X + C.X) / 3f, (A.Y + B.Y + C.Y) / 3f, A.Z);
            if (Holds(Middle, HalfW, HalfL))
            {
                return true;
            }

            float Cose = (float)System.Math.Cos(Angle);
            float Sine = (float)System.Math.Sin(Angle);
            Vector3 P0 = Corner(-HalfW, -HalfL, Cose, Sine);
            Vector3 P1 = Corner(HalfW, -HalfL, Cose, Sine);
            Vector3 P2 = Corner(HalfW, HalfL, Cose, Sine);
            Vector3 P3 = Corner(-HalfW, HalfL, Cose, Sine);
            if (InsideTriangle(P0, A, B, C) || InsideTriangle(P1, A, B, C) || InsideTriangle(P2, A, B, C) || InsideTriangle(P3, A, B, C))
            {
                return true;
            }

            return EdgeHits(A, B, HalfW, HalfL) || EdgeHits(B, C, HalfW, HalfL) || EdgeHits(C, A, HalfW, HalfL);
        }

        bool Holds(Vector3 Point, float HalfW, float HalfL)
        {
            float Along;
            float Across;
            MapToLocal(Point.X, Point.Y, out Along, out Across);
            return System.Math.Abs(Along) <= HalfW && System.Math.Abs(Across) <= HalfL;
        }

        Vector3 Corner(float Along, float Across, float Cose, float Sine)
        {
            return new Vector3(Position.X + Along * Cose - Across * Sine, Position.Y + Along * Sine + Across * Cose, Position.Z);
        }

        bool EdgeHits(Vector3 A, Vector3 B, float HalfW, float HalfL)
        {
            float AX;
            float AY;
            float BX;
            float BY;
            MapToLocal(A.X, A.Y, out AX, out AY);
            MapToLocal(B.X, B.Y, out BX, out BY);
            return SegmentCrosses(AX, AY, BX, BY, -HalfW, -HalfL, HalfW, HalfL);
        }

        static bool InsideTriangle(Vector3 Point, Vector3 A, Vector3 B, Vector3 C)
        {
            float AB = Edge(A, B, Point);
            float BC = Edge(B, C, Point);
            float CA = Edge(C, A, Point);
            bool Negative = AB < -0.01f || BC < -0.01f || CA < -0.01f;
            bool Positive = AB > 0.01f || BC > 0.01f || CA > 0.01f;
            return !(Negative && Positive);
        }

        static float Edge(Vector3 From, Vector3 To, Vector3 Point)
        {
            return (To.X - From.X) * (Point.Y - From.Y) - (To.Y - From.Y) * (Point.X - From.X);
        }

        public float Tread(Vector3 Point)
        {
            bool AlongX = Width >= Length;
            float Start;
            if (AlongX)
            {
                Start = Position.X - Width * 0.5f;
            }
            else
            {
                Start = Position.Y - Length * 0.5f;
            }
            float End;
            if (AlongX)
            {
                End = Position.X + Width * 0.5f;
            }
            else
            {
                End = Position.Y + Length * 0.5f;
            }
            float At;
            if (AlongX)
            {
                At = Point.X;
            }
            else
            {
                At = Point.Y;
            }
            float Span = End - Start;
            if (Span < 0.01f)
            {
                return Position.Z;
            }

            float T = (At - Start) / Span;
            if (T < 0f)
            {
                T = 0f;
            }
            else if (T > 1f)
            {
                T = 1f;
            }

            return Position.Z + T * Height;
        }

        static bool SegmentCrosses(float X0, float Y0, float X1, float Y1, float MinX, float MinY, float MaxX, float MaxY)
        {
            float T0 = 0f;
            float T1 = 1f;
            float DX = X1 - X0;
            float DY = Y1 - Y0;
            if (!Clip(-DX, X0 - MinX, ref T0, ref T1))
            {
                return false;
            }

            if (!Clip(DX, MaxX - X0, ref T0, ref T1))
            {
                return false;
            }

            if (!Clip(-DY, Y0 - MinY, ref T0, ref T1))
            {
                return false;
            }

            if (!Clip(DY, MaxY - Y0, ref T0, ref T1))
            {
                return false;
            }

            return T0 <= T1;
        }

        static bool Clip(float Direction, float Room, ref float T0, ref float T1)
        {
            if (System.Math.Abs(Direction) < 0.00001f)
            {
                return Room >= 0f;
            }

            float T = Room / Direction;
            if (Direction < 0f)
            {
                if (T > T1)
                {
                    return false;
                }

                if (T > T0)
                {
                    T0 = T;
                }
            }
            else
            {
                if (T < T0)
                {
                    return false;
                }

                if (T < T1)
                {
                    T1 = T;
                }
            }

            return true;
        }
    }

    public abstract class PlacedPiece : ILifeInteractable
    {
        // A tilted collision box is cut into slices once the upright box around it holds this many times its own volume.
        const float TiltWasteLimit = 1.25f;
        // The most slices a tilted collision box is cut into along its longest side.
        const int MostTiltSlices = 3;

        internal System.Guid CatalogMemberId;
        public BoxVolume Body;
        public string Interaction;
        public Vector3 Swatch;
        // The paint the editor laid over the piece, multiplied with its model or box color. White leaves the piece as authored.
        public Vector3 Paint;
        public int Price;
        public string Model;
        public float ModelMeters;
        public Vector3 ModelShift;

        // Tells the rays that pass by it.
        public readonly PieceReach SolidReach;
        public readonly PiecePose DrawnPose;

        public Structure Structure { get; internal set; }

        protected PlacedPiece()
        {
            Paint = Vector3.One;
            SolidReach = new PieceReach(this);
            DrawnPose = new PiecePose(this);
        }

        // True for a piece whose solids move or change without its size or its model changing, as the leaf of a door.
        public virtual bool ChangesShape()
        {
            return false;
        }

        // How far from its position what stops a ray reaches on the ground.
        public abstract float GetSolidReach();

        public string InteractionName
        {
            get
            {
                return Interaction;
            }
        }

        public float InteractionWidth
        {
            get
            {
                return Width;
            }
        }

        public float InteractionLength
        {
            get
            {
                return Length;
            }
        }

        public int InteractionFloor
        {
            get
            {
                return Floor;
            }
        }

        public Vector3 Position
        {
            get
            {
                return Body.Position;
            }
        
            set
            {
                if (Body.Position != value)
                {
                    Body.Position = value;
                    Moved();
                }
            }
        }

        public float Width
        {
            get
            {
                return Body.Width;
            }
        
            set
            {
                if (Body.Width != value)
                {
                    Body.Width = value;
                    Moved();
                }
            }
        }

        public float Height
        {
            get
            {
                return Body.Height;
            }
        
            set
            {
                if (Body.Height != value)
                {
                    Body.Height = value;
                    Moved();
                }
            }
        }

        public float Length
        {
            get
            {
                return Body.Length;
            }
        
            set
            {
                if (Body.Length != value)
                {
                    Body.Length = value;
                    Moved();
                }
            }
        }

        public float Angle
        {
            get
            {
                return Body.Angle;
            }
        
            set
            {
                if (Body.Angle != value)
                {
                    Body.Angle = value;
                    Moved();
                }
            }
        }

        public float Pitch
        {
            get
            {
                return Body.Pitch;
            }

            set
            {
                if (Body.Pitch != value)
                {
                    Body.Pitch = value;
                    Moved();
                }
            }
        }

        public float Roll
        {
            get
            {
                return Body.Roll;
            }

            set
            {
                if (Body.Roll != value)
                {
                    Body.Roll = value;
                    Moved();
                }
            }
        }

        public int Floor
        {
            get
            {
                return Body.Floor;
            }
        
            set
            {
                Body.Floor = value;
            }
        }

        public bool TryGetInteractionPosition(MapInfo Area, out Vector3 InteractionPosition)
        {
            InteractionPosition = ChunkOrigin.PieceToChunk(Area, this, Position);
            return true;
        }

        public bool FootprintContains(float X, float Y)
        {
            return Body.FootprintContains(X, Y);
        }

        public void MapToLocal(float X, float Y, out float Along, out float Across)
        {
            Body.MapToLocal(X, Y, out Along, out Across);
        }

        public virtual BoxVolume Reach()
        {
            return Body;
        }

        protected IEnumerable<BoxVolume> ModelVolumes(Vector3 Scale, BoundingBox[] Parts, float LocalYaw = 0f, float[] ArrayLocalYaw = null, bool Overhead = false)
        {
            float C = System.MathF.Cos(Angle);
            float S = System.MathF.Sin(Angle);
            for (int P = 0; P < Parts.Length; P++)
            {
                BoundingBox ModelPartBounds = Parts[P];
                float PartYaw = LocalYaw;
                if (ArrayLocalYaw != null)
                {
                    PartYaw += ArrayLocalYaw[P];
                }
                float LocalC = System.MathF.Cos(PartYaw);
                float LocalS = System.MathF.Sin(PartYaw);
                Vector3 Anchor = (ModelPartBounds.Min + ModelPartBounds.Max) * 0.5f;
                Vector3 At = new Vector3(Anchor.X * LocalC - Anchor.Z * LocalS, ModelPartBounds.Min.Y, Anchor.X * LocalS + Anchor.Z * LocalC);
                Vector3 Center = (At + ModelShift) * Scale;
                Vector3 Size = (ModelPartBounds.Max - ModelPartBounds.Min) * Scale;
                if (Overhead)
                {
                    // The beam's upright Y axis becomes its run. Its top stays at the ceiling.
                    Center = new Vector3(Center.X, (Height - Size.Z) * 0.5f - Center.Z, Center.Y + (Size.Y - Length) * 0.5f);
                    Size = new Vector3(Size.X, Size.Z, Size.Y);
                }

                BoxVolume Solid = new BoxVolume();
                Solid.Position = Position + new Vector3(Center.X * C - Center.Z * S, Center.X * S + Center.Z * C, Center.Y);
                Solid.Width = Size.X;
                Solid.Length = Size.Z;
                Solid.Height = Size.Y;
                Solid.Angle = Angle + PartYaw;
                Solid.Floor = Floor;
                yield return Solid;
            }
        }

        // The model's collision boxes turned with the piece's tilt. Each box becomes the upright box around its tilted corners, so a
        // piece hung upside down or laid against a wall collides where it is drawn. A long box turned off its axes is first cut into
        // slices across its longest side, so the upright boxes around the slices keep close to it. A squat box gains nothing from it.
        protected IEnumerable<BoxVolume> TiltedModelVolumes(Vector3 Scale, BoundingBox[] Parts, float[] ArrayLocalYaw)
        {
            Matrix Tilt = Body.GetModelTilt();
            for (int P = 0; P < Parts.Length; P++)
            {
                float PartYaw = 0f;
                if (ArrayLocalYaw != null)
                {
                    PartYaw = ArrayLocalYaw[P];
                }

                BoundingBox Part = Parts[P];
                Vector3 PartSize = Part.Max - Part.Min;
                BoxVolume Whole = GetUprightTiltedBox(Part.Min, Part.Max, PartYaw, Scale, Tilt);
                float TiltedVolume = PartSize.X * PartSize.Y * PartSize.Z * Scale.X * Scale.Y * Scale.Z;
                if (Whole.Width * Whole.Length * Whole.Height <= TiltedVolume * TiltWasteLimit)
                {
                    yield return Whole;
                    continue;
                }

                // As many slices as the longest side holds the next longest, so each slice is about as long as it is wide.
                float Longest = System.MathF.Max(PartSize.X, System.MathF.Max(PartSize.Y, PartSize.Z));
                float Shortest = System.MathF.Min(PartSize.X, System.MathF.Min(PartSize.Y, PartSize.Z));
                float Middle = System.MathF.Max(PartSize.X + PartSize.Y + PartSize.Z - Longest - Shortest, .0001f);
                int SliceCount = MathHelper.Clamp((int)System.MathF.Round(Longest / Middle), 1, MostTiltSlices);
                Vector3 SliceStep = Vector3.Zero;
                if (PartSize.X == Longest)
                {
                    SliceStep.X = PartSize.X / SliceCount;
                }
                else if (PartSize.Y == Longest)
                {
                    SliceStep.Y = PartSize.Y / SliceCount;
                }
                else
                {
                    SliceStep.Z = PartSize.Z / SliceCount;
                }

                Vector3 SliceSize = PartSize - SliceStep * (SliceCount - 1);
                for (int S = 0; S < SliceCount; S++)
                {
                    Vector3 SliceMin = Part.Min + SliceStep * S;
                    yield return GetUprightTiltedBox(SliceMin, SliceMin + SliceSize, PartYaw, Scale, Tilt);
                }
            }
        }

        // The upright box, turned with the piece's heading, around the model box from Min to Max once turned by its yaw and tilted.
        BoxVolume GetUprightTiltedBox(Vector3 Min, Vector3 Max, float PartYaw, Vector3 Scale, Matrix Tilt)
        {
            float LocalC = System.MathF.Cos(PartYaw);
            float LocalS = System.MathF.Sin(PartYaw);
            Vector3 Low = new Vector3(float.PositiveInfinity);
            Vector3 High = new Vector3(float.NegativeInfinity);
            foreach (Vector3 ModelCorner in new BoundingBox(Min, Max).GetCorners())
            {
                Vector3 Turned = new Vector3(ModelCorner.X * LocalC - ModelCorner.Z * LocalS, ModelCorner.Y, ModelCorner.X * LocalS + ModelCorner.Z * LocalC);
                Vector3 Corner = Vector3.Transform((Turned + ModelShift) * Scale, Tilt);
                Low = Vector3.Min(Low, Corner);
                High = Vector3.Max(High, Corner);
            }

            float C = System.MathF.Cos(Angle);
            float S = System.MathF.Sin(Angle);
            Vector3 Center = new Vector3((Low.X + High.X) * .5f, Low.Y, (Low.Z + High.Z) * .5f);
            BoxVolume Solid = new BoxVolume();
            Solid.Position = Position + new Vector3(Center.X * C - Center.Z * S, Center.X * S + Center.Z * C, Center.Y);
            Solid.Width = High.X - Low.X;
            Solid.Length = High.Z - Low.Z;
            Solid.Height = High.Y - Low.Y;
            Solid.Angle = Angle;
            Solid.Floor = Floor;
            return Solid;
        }

        internal void FitModel(string ModelPath, Vector3 Origin, Vector3 Min, Vector3 Max, float Yaw, Vector3 Tint)
        {
            const float Meter = PracticeMath.UnitsPerMeter;
            Vector3 Extent = Max - Min;
            Vector3 Mid = (Max + Min) * 0.5f;
            float Cos = System.MathF.Cos(Yaw);
            float Sin = System.MathF.Sin(Yaw);
            Position = Meter * new Vector3(Origin.X + Mid.X * Cos - Mid.Z * Sin, Origin.Z + Mid.X * Sin + Mid.Z * Cos, Origin.Y + Min.Y);
            Width = Extent.X * Meter;
            Length = Extent.Z * Meter;
            Height = Extent.Y * Meter;
            Model = ModelPath;
            ModelShift = new Vector3(-Mid.X, -Min.Y, -Mid.Z);
            ModelMeters = Extent.Y;
            Angle = Yaw;
            Swatch = Tint;
        }

        internal virtual void SetTransform(Vector3 NewPosition, float NewAngle)
        {
            Position = NewPosition;
            Angle = NewAngle;
        }

        // Sends away the people using the piece before its shape changes. Only furniture is used.
        public virtual void ReleaseUsers()
        {
        }

        public void Moved()
        {
            if (Structure != null)
            {
                Structure.Stale();
            }
        }
    }

    public class FurnitureItem : PlacedPiece
    {
        // When a lamp gives light: all day, or only between dusk and dawn.
        public enum LampSchedules { Always, Night }

        // A light built into a generated building, which has no card in the build catalog.
        public const string LampName = "Lamp";

        internal readonly List<LifeSimStep> Reservations;
        public BoxKind Kind;
        public bool Upright;
        public bool Open;
        // A locked door leaf stays shut for people: the player's Open choice, NPC passages and entrance walks refuse it. Logic
        // can still open or close it.
        public bool Locked;
        // The spell that keeps it shut. Null for none. No save holds it.
        public SpellLockedDoor SpellLock;
        internal System.Guid EntranceId;
        internal System.Guid PlaytestId;
        public float DoorSwing = -1f;
        public float DeskOpening = -1f;
        public bool RoomProp;
        public List<ConvexBrush> Brushes;
        // The light of a lamp piece. A reach of 0 keeps the reach of the model's light or the default lamp reach.
        public Vector3 LightColor;
        public float LightIntensity = 1f;
        public float LightReach;
        public LampSchedules LightSchedule;
        // A looping sound the piece plays around it, or empty. The radius is in world units.
        public string SoundFile = string.Empty;
        public float SoundRadius = 8f * PracticeMath.UnitsPerMeter;
        public float SoundVolume = 1f;
        // Null until its shape is asked for.
        private KeptCollider LastCollider;

        public bool IsRope
        {
            get
            {
                return Interaction == "Rope";
            }
        }

        public FurnitureItem()
        {
            Reservations = new List<LifeSimStep>();
            LightColor = LampGlow.Color;
        }

        // Whether the piece's light or sound differs from a fresh piece, so the furniture block must store emitters.
        public bool HasEmitterSettings()
        {
            return LightColor != LampGlow.Color || LightIntensity != 1f || LightReach != 0f || LightSchedule != LampSchedules.Always || SoundFile.Length > 0
                || SoundRadius != 8f * PracticeMath.UnitsPerMeter || SoundVolume != 1f;
        }

        public bool HasSound()
        {
            return SoundFile.Length > 0;
        }

        // Whether the piece may tilt in pitch and roll: small decorative pieces only. Doors, collision, seats, needs, lights,
        // hanging chains, recesses, counters and cooking keep a level heading.
        public bool SupportsFullRotation()
        {
            CatalogItem Card = BuildCatalog.Find(Interaction);
            if (Card == null || Kind == BoxKind.DoorLeaf || Brushes != null || Card.Seat)
            {
                return false;
            }

            if (Card.Comfort != 0 || Card.Food != 0 || Card.Fun != 0 || Card.Hygiene != 0)
            {
                return false;
            }

            if (Card.Hanging != null || !string.IsNullOrEmpty(Card.RecessProp) || Card.CounterSection || Card.CookingStation || Card.HasPointLight)
            {
                return false;
            }

            // Tabletop props such as cups and tankards keep their small upright collision when tilted; nothing walks into them.
            if (Card.Rule == PlaceRule.Surface)
            {
                return true;
            }

            // Cave pieces lie against rock at any angle; their model collision follows the tilt.
            if (Card.Page == CatalogPage.Cavern)
            {
                return true;
            }

            return Card.Page == CatalogPage.Decorative && (Card.Rule == PlaceRule.Floor || Card.Rule == PlaceRule.Wall) && !HasModelCollision();
        }

        public void CopyEmitter(FurnitureItem Source)
        {
            LightColor = Source.LightColor;
            LightIntensity = Source.LightIntensity;
            LightReach = Source.LightReach;
            LightSchedule = Source.LightSchedule;
            SoundFile = Source.SoundFile;
            SoundRadius = Source.SoundRadius;
            SoundVolume = Source.SoundVolume;
        }


        internal override void SetTransform(Vector3 NewPosition, float NewAngle)
        {
            if (Brushes != null)
            {
                Vector3 OldPivot = new Vector3(Position.X, Position.Z, Position.Y);
                Vector3 NewPivot = new Vector3(NewPosition.X, NewPosition.Z, NewPosition.Y);
                Matrix Rotation = Matrix.CreateRotationY(Angle - NewAngle);
                foreach (ConvexBrush Brush in Brushes)
                {
                    for (int P = 0; P < Brush.Planes.Count; P++)
                    {
                        Vector4 Plane = Brush.Planes[P];
                        Vector3 Normal = new Vector3(Plane.X, Plane.Y, Plane.Z);
                        Vector3 Rotated = Vector3.TransformNormal(Normal, Rotation);
                        Brush.Planes[P] = new Vector4(Rotated, Plane.W - Vector3.Dot(Normal, OldPivot) + Vector3.Dot(Rotated, NewPivot));
                    }
                }
            }
            base.SetTransform(NewPosition, NewAngle);
        }

        public override void ReleaseUsers()
        {
            FurnitureUse.ReleaseAll(this);
        }

        public override BoxVolume Reach()
        {
            if (Brushes == null || Brushes.Count == 0)
            {
                return Body;
            }

            Vector3 Min = new Vector3(float.MaxValue);
            Vector3 Max = new Vector3(float.MinValue);
            StructureWorld.Grow(Body, Vector2.Zero, 0f, ref Min, ref Max);
            foreach (ConvexBrush ActiveBrush in Brushes)
            {
                if (ActiveBrush == null)
                {
                    continue;
                }

                // Brush points are chunk-local render space: Y is up.
                foreach (Vector3 ActivePoint in ActiveBrush.SolidPoints())
                {
                    Min = Vector3.Min(Min, new Vector3(ActivePoint.X, ActivePoint.Z, ActivePoint.Y));
                    Max = Vector3.Max(Max, new Vector3(ActivePoint.X, ActivePoint.Z, ActivePoint.Y));
                }
            }

            BoxVolume Around = new BoxVolume();
            Around.Position = new Vector3((Min.X + Max.X) * 0.5f, (Min.Y + Max.Y) * 0.5f, Min.Z);
            Around.Width = Max.X - Min.X;
            Around.Length = Max.Y - Min.Y;
            Around.Height = Max.Z - Min.Z;
            Around.Floor = Body.Floor;
            return Around;
        }

        public bool BlocksBody()
        {
            float MinimumHeight = 2f;
            if (string.IsNullOrEmpty(Model) && string.IsNullOrEmpty(Interaction))
            {
                MinimumHeight = .01f;
            }
            return Kind != BoxKind.Passable && !IsRope && Body.Width > 0.01f && Body.Length > 0.01f && Body.Height > MinimumHeight;
        }

        BoxVolume CollisionBody()
        {
            if (Kind == BoxKind.DoorLeaf)
            {
                return BuiltDoor.Solid(this);
            }
            return Body;
        }

        public override bool ChangesShape()
        {
            return Kind == BoxKind.DoorLeaf || Open || (Brushes != null && Brushes.Count > 0);
        }

        public override float GetSolidReach()
        {
            float Farthest = PieceReach.GetPlanReach(Position, Body);
            foreach (BoxVolume Solid in CollisionVolumes())
            {
                Farthest = System.Math.Max(Farthest, PieceReach.GetPlanReach(Position, Solid));
            }

            return Farthest;
        }

        // The physics ask for it at every picture, and the catalog is locked while it answers.
        private FurnitureCollider GetCollider()
        {
            KeptCollider Kept = LastCollider;
            if (Kept == null || Kept.Model != Model)
            {
                Kept = new KeptCollider(Model, BuildCatalog.FurnitureCollision(Model));
                LastCollider = Kept;
            }

            return Kept.Collider;
        }

        internal bool HasModelCollision()
        {
            FurnitureCollider Collider = GetCollider();
            return (Collider != null && Collider.ArrayBounds.Length > 0) || (Open && BuildCatalog.FurnitureOpenCollision(Model) != null);
        }

        internal IEnumerable<BoxVolume> OpenCollisionVolumes()
        {
            BoundingBox[] ArrayBounds = BuildCatalog.FurnitureOpenCollision(Model);
            if (ArrayBounds == null || ModelMeters <= 0f)
            {
                return System.Array.Empty<BoxVolume>();
            }

            return ModelVolumes(new Vector3(Height / ModelMeters), ArrayBounds);
        }

        internal IEnumerable<BoxVolume> CollisionVolumes()
        {
            FurnitureCollider Collider = GetCollider();
            if (Collider != null && Collider.ArrayBounds.Length > 0 && ModelMeters > 0f && Body.HasTilt())
            {
                foreach (BoxVolume Solid in TiltedModelVolumes(new Vector3(Height / ModelMeters), Collider.ArrayBounds, Collider.ArrayYaw))
                {
                    yield return Solid;
                }
            }
            else if (Collider != null && Collider.ArrayBounds.Length > 0 && ModelMeters > 0f)
            {
                foreach (BoxVolume Solid in ModelVolumes(new Vector3(Height / ModelMeters), Collider.ArrayBounds, 0f, Collider.ArrayYaw))
                {
                    yield return Solid;
                }
            }
            else
            {
                yield return CollisionBody();
            }
            if (Open)
            {
                foreach (BoxVolume OpenPart in OpenCollisionVolumes())
                {
                    yield return OpenPart;
                }
            }
        }

        internal BoxVolume VisibleBody()
        {
            if (Kind == BoxKind.DoorLeaf)
            {
                return BuiltDoor.Visible(this);
            }
            return Body;
        }

        public bool HitsMove(Vector3 From, Vector3 To)
        {
            if (BlocksBody())
            {
                foreach (BoxVolume Solid in CollisionVolumes())
                {
                    if (Solid.Hits(From, To))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool Contains(Vector3 Point)
        {
            return Body.Contains(Point);
        }

        public Vector3 Beside()
        {
            CatalogItem Card = BuildCatalog.Find(Interaction);
            float Clearance = PhysicsManager.CharacterRadius + 4f;
            Vector3 Offset;
            if (Card != null && Card.Approach == ApproachSide.Front)
            {
                Offset = new Vector3(0f, Body.Length * 0.5f + Clearance, 0f);
            }
            else if (Card != null && Card.Approach == ApproachSide.Back)
            {
                Offset = new Vector3(0f, -Body.Length * 0.5f - Clearance, 0f);
            }
            else
            {
                Offset = new Vector3(-Body.Width * 0.5f - Clearance, 0f, 0f);
            }
            float C = (float)System.Math.Cos(Body.Angle);
            float S = (float)System.Math.Sin(Body.Angle);
            return Body.Position + new Vector3(Offset.X * C - Offset.Y * S, Offset.X * S + Offset.Y * C, 0f);
        }

        public NavOffMeshLink Link()
        {
            Vector3 Start = Body.Position - new Vector3(Body.Length * 0.5f, 0f, 0f);
            Vector3 End = Body.Position + new Vector3(Body.Length * 0.5f, 0f, 0f);
            return new NavOffMeshLink(Traversal.Rope, Start, End);
        }

        public NavOffMeshLink LinkFor(TraversalCapabilities BodyCaps)
        {
            if (!IsRope || BodyCaps == null || !BodyCaps.Allows(Traversal.Rope))
            {
                return null;
            }

            return Link();
        }
    }

    public class BuildingItem : PlacedPiece
    {
        public BuildingKind Kind;

        public override BoxVolume Reach()
        {
            BoxVolume Hull;
            if (!TryHull(out Hull))
            {
                return Body;
            }

            Hull.Width = System.Math.Max(Hull.Width, Body.Width);
            Hull.Length = System.Math.Max(Hull.Length, Body.Length);
            Hull.Height = System.Math.Max(Hull.Height, Body.Height);
            return Hull;
        }

        public bool BlocksBody()
        {
            if (Kind == BuildingKind.Wall || Kind == BuildingKind.Window || Kind == BuildingKind.Beam || Kind == BuildingKind.OverheadBeam)
            {
                SurfaceItem Surface = WallCatalog.FittedModel(Model);
                if (Surface != null && (Surface.Use == SurfaceUse.WallSection || Surface.Use == SurfaceUse.Beam) && Surface.CollisionBounds != null && Surface.CollisionBounds.Length > 0)
                {
                    return false;
                }
            }

            bool Solid = Kind == BuildingKind.Wall || Kind == BuildingKind.Beam || Kind == BuildingKind.OverheadBeam
                || (Kind == BuildingKind.Window && WallCatalog.FittedModel(Model) != null);
            return Solid && Body.Width > 0.01f && Body.Length > 0.01f && Body.Height > 0.01f;
        }

        public bool TryHull(out BoxVolume Volume)
        {
            Volume = Body;
            if (string.IsNullOrEmpty(Model) || Model.IndexOf("Medieval Village Pack", System.StringComparison.OrdinalIgnoreCase) < 0
                || Model.IndexOf("Path_", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false;
            }

            bool Piece = Model.IndexOf("Props", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float Fit;
            if (Piece)
            {
                Fit = 2.5f;
            }
            else
            {
                Fit = 5f;
            }
            float Scale;
            if (ModelMeters > 0.01f)
            {
                Scale = Height / ModelMeters * Fit;
            }
            else
            {
                Scale = Fit;
            }
            float WidthAdjustment;

            if (Piece)
            {
                WidthAdjustment = 0.7f;
            }
            else
            {
                WidthAdjustment = 2.2f;
            }

            Volume.Width = (WidthAdjustment) * Scale;
            float LengthAdjustment;

            if (Piece)
            {
                LengthAdjustment = 0.6f;
            }
            else
            {
                LengthAdjustment = 2.6f;
            }

            Volume.Length = (LengthAdjustment) * Scale;
            float HeightAdjustment;

            if (Piece)
            {
                HeightAdjustment = 1.1f;
            }
            else
            {
                HeightAdjustment = 3.2f;
            }

            Volume.Height = (HeightAdjustment) * Scale;
            return Volume.Width > 0.5f && Volume.Height > 2f;
        }

        public override float GetSolidReach()
        {
            float Farthest = PieceReach.GetPlanReach(Position, Reach());
            foreach (BoxVolume Solid in ModelSolids())
            {
                Farthest = System.Math.Max(Farthest, PieceReach.GetPlanReach(Position, Solid));
            }

            foreach (BoxVolume Surface in WalkSurfaces())
            {
                Farthest = System.Math.Max(Farthest, PieceReach.GetPlanReach(Position, Surface));
            }

            Farthest = System.Math.Max(Farthest, GetFarthestCorner(WalkTriangles()));
            return System.Math.Max(Farthest, GetFarthestCorner(SolidTriangles()));
        }

        private float GetFarthestCorner(IEnumerable<PieceTriangle> ListTriangle)
        {
            Vector2 Middle = new Vector2(Position.X, Position.Y);
            float Farthest = 0f;
            foreach (PieceTriangle Triangle in ListTriangle)
            {
                Farthest = System.Math.Max(Farthest, Vector2.Distance(Middle, new Vector2(Triangle.A.X, Triangle.A.Y)));
                Farthest = System.Math.Max(Farthest, Vector2.Distance(Middle, new Vector2(Triangle.B.X, Triangle.B.Y)));
                Farthest = System.Math.Max(Farthest, Vector2.Distance(Middle, new Vector2(Triangle.C.X, Triangle.C.Y)));
            }

            return Farthest;
        }

        internal bool HasModelCollision()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            return Surface != null && Surface.CollisionBounds != null && Surface.CollisionBounds.Length > 0;
        }

        internal bool HasWalkSurface()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            return Surface != null && (Surface.WalkMesh != null || (Surface.WalkSurfaceBounds != null && Surface.WalkSurfaceBounds.Length > 0));
        }

        internal int WalkTriangleCount()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null || Surface.WalkMesh == null)
            {
                return 0;
            }

            return Surface.WalkMesh.Length;
        }

        internal int SolidTriangleCount()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null || Surface.SolidMesh == null)
            {
                return 0;
            }

            return Surface.SolidMesh.Length;
        }

        internal IEnumerable<PieceTriangle> WalkTriangles()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null || Surface.WalkMesh == null)
            {
                return System.Array.Empty<PieceTriangle>();
            }

            return ModelTriangles(Surface, Surface.WalkMesh);
        }

        internal IEnumerable<PieceTriangle> SolidTriangles()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null || Surface.SolidMesh == null)
            {
                return System.Array.Empty<PieceTriangle>();
            }

            return ModelTriangles(Surface, Surface.SolidMesh);
        }

        IEnumerable<PieceTriangle> ModelTriangles(SurfaceItem Surface, PieceTriangle[] ArrayTriangles)
        {
            Vector3 Scale = Surface.ModelScale(Body);
            Matrix Transform = Matrix.CreateTranslation(ModelShift.X, ModelShift.Z, ModelShift.Y) * Matrix.CreateScale(Scale.X, Scale.Z, Scale.Y)
                * Matrix.CreateRotationZ(Angle) * Matrix.CreateTranslation(Position);
            foreach (PieceTriangle Triangle in ArrayTriangles)
            {
                yield return new PieceTriangle(Vector3.Transform(Triangle.A, Transform), Vector3.Transform(Triangle.B, Transform), Vector3.Transform(Triangle.C, Transform));
            }
        }

        internal float WalkHeightAt(float X, float Y)
        {
            if (!FootprintContains(X, Y))
            {
                return float.NegativeInfinity;
            }

            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface != null && Surface.WalkMesh != null)
            {
                float Along;
                float Across;
                MapToLocal(X, Y, out Along, out Across);
                Vector3 Scale = Surface.ModelScale(Body);
                float XInMesh = Along / Scale.X - ModelShift.X;
                float YInMesh = Across / Scale.Z - ModelShift.Z;
                float Height = float.NegativeInfinity;
                foreach (PieceTriangle Triangle in Surface.WalkMesh)
                {
                    Height = System.MathF.Max(Height, Triangle.HeightAt(XInMesh, YInMesh));
                }
                return Position.Z + (Height + ModelShift.Y) * Scale.Y;
            }

            if (!HasWalkSurface())
            {
                return Position.Z + Height;
            }

            float Top = float.NegativeInfinity;
            foreach (BoxVolume WalkSurface in WalkSurfaces())
            {
                if (WalkSurface.FootprintContains(X, Y))
                {
                    Top = System.MathF.Max(Top, WalkSurface.Position.Z + WalkSurface.Height);
                }
            }

            return Top;
        }

        // Whether people walk into the piece itself, as into the hold of a wreck. Only its own parts stand in the way of what is behind them.
        public bool HoldsPeople()
        {
            const float NarrowestHall = 4f * PracticeMath.UnitsPerMeter;
            return Width > NarrowestHall && Length > NarrowestHall && BlocksWithModel();
        }

        internal bool BlocksWithModel()
        {
            return Kind != BuildingKind.Stairs && HasModelCollision();
        }

        internal IEnumerable<BoxVolume> ModelSolids()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null || Surface.CollisionBounds == null)
            {
                return System.Array.Empty<BoxVolume>();
            }

            bool Overhead = Kind == BuildingKind.OverheadBeam;
            return ModelVolumes(Surface.ModelScale(Body, Overhead), Surface.CollisionBounds, Surface.CollisionYaw, Surface.ArrayCollisionYaw, Overhead);
        }

        internal IEnumerable<BoxVolume> FloorSurfaces()
        {
            if (HasWalkSurface())
            {
                return WalkSurfaces();
            }

            if (Kind == BuildingKind.Floor && (string.IsNullOrEmpty(Model) || (Floor > 0 && WallCatalog.FittedModel(Model) != null)))
            {
                return new BoxVolume[] { Body };
            }

            return System.Array.Empty<BoxVolume>();
        }

        internal IEnumerable<BoxVolume> WalkSurfaces()
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null || Surface.WalkSurfaceBounds == null)
            {
                return System.Array.Empty<BoxVolume>();
            }

            return ModelVolumes(Surface.ModelScale(Body), Surface.WalkSurfaceBounds);
        }

        public bool HitsMove(Vector3 From, Vector3 To)
        {
            if (SolidTriangleCount() > 0)
            {
                Vector3 Travel = To - From;
                float Distance = Travel.Length();
                if (Distance > 0f)
                {
                    Ray Line = new Ray(From, Travel / Distance);
                    foreach (PieceTriangle Face in SolidTriangles())
                    {
                        if (ChunkSurfaceQuery.HitTriangle(Line, Face.A, Face.B, Face.C, ref Distance, out _))
                        {
                            return true;
                        }
                    }
                }
            }

            if (BlocksBody() && Body.Hits(From, To))
            {
                return true;
            }
            if (BlocksWithModel())
            {
                foreach (BoxVolume Solid in ModelSolids())
                {
                    if (Solid.Hits(From, To))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // The model of stairs takes more room than its treads: its sides, its rail, and the floor before its first step.
        public bool HasTreadAt(float X, float Y)
        {
            if (!FootprintContains(X, Y))
            {
                return false;
            }

            if (!HasModelCollision())
            {
                return true;
            }

            foreach (BoxVolume Solid in ModelSolids())
            {
                if (Solid.FootprintContains(X, Y))
                {
                    return true;
                }
            }

            return false;
        }

        public float Tread(Vector3 Point)
        {
            if (Kind != BuildingKind.Stairs || !HasModelCollision())
            {
                return Body.Tread(Point);
            }

            float Height = Position.Z;
            foreach (BoxVolume Solid in ModelSolids())
            {
                if (Solid.FootprintContains(Point.X, Point.Y))
                {
                    Height = System.Math.Max(Height, Solid.Position.Z + Solid.Height);
                }
            }
            return Height;
        }
    }

}
