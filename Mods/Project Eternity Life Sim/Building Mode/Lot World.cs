using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One rectangle of a lot in the lot's frame. Angle turns it around its own center so lots can follow roads.
    /// </summary>
    public struct LotRect
    {
        public Vector2 Center;
        public Vector2 Half;
        public float Angle;

        public LotRect(Vector2 Center, Vector2 Half, float Angle)
        {
            this.Center = Center;
            this.Half = Half;
            this.Angle = Angle;
        }

        public bool Contains(float X, float Y)
        {
            float DX = X - Center.X;
            float DY = Y - Center.Y;
            float Cos = (float)Math.Cos(Angle);
            float Sin = (float)Math.Sin(Angle);
            float AlongX = DX * Cos + DY * Sin;
            float AlongY = -DX * Sin + DY * Cos;
            return Math.Abs(AlongX) <= Half.X && Math.Abs(AlongY) <= Half.Y;
        }

        public float SignedDistance(float X, float Y)
        {
            float DX = X - Center.X;
            float DY = Y - Center.Y;
            float Cos = (float)Math.Cos(Angle);
            float Sin = (float)Math.Sin(Angle);
            float AlongX = DX * Cos + DY * Sin;
            float AlongY = -DX * Sin + DY * Cos;
            float OutsideX = Math.Abs(AlongX) - Half.X;
            float OutsideY = Math.Abs(AlongY) - Half.Y;
            if (OutsideX <= 0f && OutsideY <= 0f)
            {
                return Math.Max(OutsideX, OutsideY);
            }

            float GapX = Math.Max(OutsideX, 0f);
            float GapY = Math.Max(OutsideY, 0f);
            return (float)Math.Sqrt(GapX * GapX + GapY * GapY);
        }

        // The same distance for HeightField.LevelPad, which samples the ground in doubles.
        public float SignedDistance(double X, double Y)
        {
            return SignedDistance(Convert.ToSingle(X), Convert.ToSingle(Y));
        }

        public static bool TryFromThreePoints(Vector2 Start, Vector2 End, Vector2 Across, out LotRect Rectangle)
        {
            Rectangle = new LotRect();
            Vector2 Axis = End - Start;
            float Length = Axis.Length();
            if (Length < 1f)
            {
                return false;
            }

            Vector2 Direction = Axis / Length;
            Vector2 Normal = new Vector2(-Direction.Y, Direction.X);
            Vector2 Offset = Across - Start;
            float Width = Math.Abs(Vector2.Dot(Offset, Normal));
            if (Width < 1f)
            {
                return false;
            }

            Vector2 Center = Start + Direction * (Length * 0.5f) + Normal * (Vector2.Dot(Offset, Normal) * 0.5f);
            Rectangle = new LotRect(Center, new Vector2(Length * 0.5f, Width * 0.5f), (float)Math.Atan2(Direction.Y, Direction.X));
            return true;
        }

        public void Bounds(out float MinX, out float MinY, out float MaxX, out float MaxY)
        {
            float Cos = Math.Abs((float)Math.Cos(Angle));
            float Sin = Math.Abs((float)Math.Sin(Angle));
            float ExtentX = Cos * Half.X + Sin * Half.Y;
            float ExtentY = Sin * Half.X + Cos * Half.Y;
            MinX = Center.X - ExtentX;
            MinY = Center.Y - ExtentY;
            MaxX = Center.X + ExtentX;
            MaxY = Center.Y + ExtentY;
        }
    }

    /// <summary>
    /// Every lot of the world. Lots live in world space; the per chunk footprints and Chunk.Zones are caches filled as chunks attach.
    /// </summary>
    public sealed class LotWorld
    {
        readonly List<BuildingZone> ListLot;
        readonly Dictionary<int, BuildingZone> DicLot;

        /// <summary>
        /// The id the next new lot gets. Saved with the lots so ids are never reused.
        /// </summary>
        public int NextId { get; internal set; } = 1;

        public IReadOnlyList<BuildingZone> Lots
        {
            get
            {
                return ListLot;
            }
        }

        public int Count
        {
            get
            {
                return ListLot.Count;
            }
        }

        public LotWorld()
        {
            ListLot = new List<BuildingZone>();
            DicLot = new Dictionary<int, BuildingZone>();
        }


        public void Reset()
        {
            foreach (BuildingZone ActiveLot in ListLot)
            {
                Forget(ActiveLot);
            }

            ListLot.Clear();
            DicLot.Clear();
            NextId = 1;
        }

        public BuildingZone Find(int Id)
        {
            BuildingZone Found;
            DicLot.TryGetValue(Id, out Found);
            return Found;
        }

        /// <summary>
        /// Registers a lot and covers the chunks already loaded. A lot without an id gets the next one; a saved id is kept.
        /// </summary>
        public void Add(BuildingZone Lot, IEnumerable<MapInfo> Loaded)
        {
            if (Lot.Rects.Count == 0)
            {
                throw new ArgumentException("A lot needs at least one rectangle.", nameof(Lot));
            }

            if (Lot.Id == 0)
            {
                Lot.Id = NextId++;
            }
            else if (DicLot.ContainsKey(Lot.Id))
            {
                throw new InvalidOperationException("Lot " + Lot.Id + " is already in the world.");
            }
            else if (Lot.Id >= NextId)
            {
                NextId = Lot.Id + 1;
            }

            ListLot.Add(Lot);
            DicLot.Add(Lot.Id, Lot);
            if (Loaded == null)
            {
                return;
            }

            foreach (MapInfo LoadedChunk in Loaded)
            {
                Cover(Lot, LoadedChunk);
            }
        }

        internal void Refresh(BuildingZone Lot, IEnumerable<MapInfo> Loaded)
        {
            Forget(Lot);
            foreach (MapInfo Chunk in Loaded)
            {
                Cover(Lot, Chunk);
            }
        }

        public void Remove(BuildingZone Lot)
        {
            if (!DicLot.Remove(Lot.Id))
            {
                return;
            }

            ListLot.Remove(Lot);
            Forget(Lot);
        }

        /// <summary>
        /// Fills the chunk's lot caches. Called once when a chunk is created.
        /// </summary>
        public void Attach(MapInfo Chunk)
        {
            if (Chunk != null)
            {
                Chunk.Lots = this;
            }
            foreach (BuildingZone ActiveLot in ListLot)
            {
                Cover(ActiveLot, Chunk);
            }
        }

        public List<BuildingZone> InTown(int Town)
        {
            List<BuildingZone> ListFound = new List<BuildingZone>();
            foreach (BuildingZone ActiveLot in ListLot)
            {
                if (ActiveLot.Town == Town)
                {
                    ListFound.Add(ActiveLot);
                }
            }

            return ListFound;
        }

        public BuildingZone At(double WorldX, double WorldY)
        {
            foreach (BuildingZone ActiveLot in ListLot)
            {
                if (ActiveLot.ContainsWorld(WorldX, WorldY))
                {
                    return ActiveLot;
                }
            }

            return null;
        }

        static void Cover(BuildingZone Lot, MapInfo Chunk)
        {
            if (Chunk == null || Chunk.MapMapContainer == null || Chunk.MapMapContainer.SpanX <= 0f || Chunk.MapMapContainer.SpanY <= 0f || Lot.Covers(Chunk))
            {
                return;
            }

            double MinX;
            double MinY;
            double MaxX;
            double MaxY;
            Lot.Bounds(out MinX, out MinY, out MaxX, out MaxY);
            double X0 = Chunk.MapMapContainer.OffsetX;
            double Y0 = Chunk.MapMapContainer.OffsetY;
            double X1 = X0 + Chunk.MapMapContainer.SpanX;
            double Y1 = Y0 + Chunk.MapMapContainer.SpanY;
            double DoorX = Lot.OriginX + Lot.Door.X;
            double DoorY = Lot.OriginY + Lot.Door.Y;
            if (DoorX >= X0 && DoorY >= Y0 && DoorX < X1 && DoorY < Y1)
            {
                Lot.EntryChunk = Chunk;
                Lot.Entry = new Vector3((float)(DoorX - X0), (float)(DoorY - Y0), Lot.Door.Z);
            }

            double Left = Math.Max(MinX, X0);
            double Right = Math.Min(MaxX, X1);
            double Top = Math.Max(MinY, Y0);
            double Bottom = Math.Min(MaxY, Y1);
            if (Right <= Left || Bottom <= Top)
            {
                return;
            }

            ZoneFootprint Foot = new ZoneFootprint(Lot);
            Foot.Chunk = Chunk;
            Foot.Min = new Vector3((float)(Left - X0), (float)(Top - Y0), Lot.Level);
            Foot.Max = new Vector3((float)(Right - X0), (float)(Bottom - Y0), Lot.Level);
            Lot.Footprints.Add(Foot);
            if (Chunk.Zones == null)
            {
                Chunk.Zones = new List<BuildingZone>();
            }

            Chunk.Zones.Add(Lot);
        }

        static void Forget(BuildingZone Lot)
        {
            foreach (ZoneFootprint LotFootprint in Lot.Footprints)
            {
                if (LotFootprint.Chunk != null && LotFootprint.Chunk.Zones != null)
                {
                    LotFootprint.Chunk.Zones.Remove(Lot);
                }
            }

            Lot.Footprints.Clear();
            Lot.EntryChunk = null;
        }
    }
}
