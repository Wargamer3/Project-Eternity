using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum BoxKind { SmallCube, Step, Long, }

    public enum BuildingKind { Wall, Door, Window, Floor, Stairs, }

    public struct BoxVolume
    {
        public Vector3 Position;
        public float Width;
        public float Height;
        public float Length;
        public float Angle;
        public int Floor;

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

        static float ReachOn(BoxVolume Box, float AxisX, float AxisY)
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
        public BoxVolume Body;
        public string Interaction;
        public Vector3 Swatch;
        public int Price;
        public string Model;
        public float ModelMeters;
        public Vector3 ModelShift;

        public Structure Structure { get; internal set; }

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
        internal readonly List<LifeSimStep> Reservations;
        public BoxKind Kind;
        public bool Upright;
        public bool Open;
        public bool RoomProp;
        public List<ConvexBrush> Brushes;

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
            return !IsRope && Body.Width > 0.01f && Body.Length > 0.01f && Body.Height > 2f;
        }

        public bool HitsMove(Vector3 From, Vector3 To)
        {
            return BlocksBody() && Body.Hits(From, To);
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
            return Kind == BuildingKind.Wall && Body.Width > 0.01f && Body.Length > 0.01f && Body.Height > 0.01f;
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

        public bool HitsMove(Vector3 From, Vector3 To)
        {
            return BlocksBody() && Body.Hits(From, To);
        }

        public float Tread(Vector3 Point)
        {
            return Body.Tread(Point);
        }
    }

}
