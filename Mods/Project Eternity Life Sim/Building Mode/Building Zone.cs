using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The part of a lot inside one loaded chunk, as a chunk-local box. A cache rebuilt from the lot, never saved.
    /// </summary>
    public class ZoneFootprint
    {
        public readonly BuildingZone Lot;
        public MapInfo Chunk;
        public Vector3 Min;
        public Vector3 Max;
        NavSourceGeometry Built;

        public NavSourceGeometry Interior
        {
            get
            {
                if (Built == null)
                {
                    Built = BuildingZones.Clip(this);
                }

                return Built;
            }
        }

        public ZoneFootprint(BuildingZone Lot)
        {
            this.Lot = Lot;
        }

        public void Stale()
        {
            Built = null;
        }
    }

    public class ZoneDraft
    {
        public bool ShowMarker;
        public Vector3 Marker;
        public bool ShowPreviewRectangle;
        public LotRect PreviewRectangle;
        public bool ShowEntry;
        public Vector3 Entry;
        public readonly List<LotRect> Rectangles;

        public ZoneDraft()
        {
            Rectangles = new List<LotRect>();
        }

    }

    /// <summary>
    /// A lot: the unit of ownership and building. Its shape is a set of rectangles around a world origin.
    /// Door is lot-local on the ground plane with an absolute height in Z.
    /// </summary>
    public class BuildingZone
    {
        public int Id;
        public int StructureId;
        public int Town = -1;
        public string Name;
        public bool Public;
        public int Price;
        public string OwnerId;
        public double OriginX;
        public double OriginY;
        public float Level;
        public bool Graded;
        public Vector3 Door;
        public Structure Structure;
        public readonly List<LotRect> Rects;
        public readonly List<ZoneFootprint> Footprints;
        public MapInfo EntryChunk;
        public Vector3 Entry;

        public BuildingZone()
        {
            Rects = new List<LotRect>();
            Footprints = new List<ZoneFootprint>();
        }


        /// <summary>
        /// An axis aligned lot between two world corners, centered on its own origin.
        /// </summary>
        public static BuildingZone Box(double MinX, double MinY, double MaxX, double MaxY)
        {
            BuildingZone Lot = new BuildingZone();
            Lot.OriginX = (Math.Min(MinX, MaxX) + Math.Max(MinX, MaxX)) * 0.5d;
            Lot.OriginY = (Math.Min(MinY, MaxY) + Math.Max(MinY, MaxY)) * 0.5d;
            Lot.Rects.Add(new LotRect(Vector2.Zero, new Vector2((float)Math.Abs(MaxX - MinX) * 0.5f, (float)Math.Abs(MaxY - MinY) * 0.5f), 0f));
            return Lot;
        }

        public void SetDoor(double WorldX, double WorldY, float Height)
        {
            Door = new Vector3((float)(WorldX - OriginX), (float)(WorldY - OriginY), Height);
        }

        public bool ContainsWorld(double WorldX, double WorldY)
        {
            float X = (float)(WorldX - OriginX);
            float Y = (float)(WorldY - OriginY);
            foreach (LotRect ActiveRect in Rects)
            {
                if (ActiveRect.Contains(X, Y))
                {
                    return true;
                }
            }

            return false;
        }

        public float SignedDistanceWorld(double WorldX, double WorldY)
        {
            float Nearest = float.MaxValue;
            float X = (float)(WorldX - OriginX);
            float Y = (float)(WorldY - OriginY);
            foreach (LotRect ActiveRect in Rects)
            {
                Nearest = Math.Min(Nearest, ActiveRect.SignedDistance(X, Y));
            }

            return Nearest;
        }

        public bool Bounds(out double MinX, out double MinY, out double MaxX, out double MaxY)
        {
            MinX = double.MaxValue;
            MinY = double.MaxValue;
            MaxX = double.MinValue;
            MaxY = double.MinValue;
            foreach (LotRect ActiveRect in Rects)
            {
                float RectMinX;
                float RectMinY;
                float RectMaxX;
                float RectMaxY;
                ActiveRect.Bounds(out RectMinX, out RectMinY, out RectMaxX, out RectMaxY);
                MinX = Math.Min(MinX, OriginX + RectMinX);
                MinY = Math.Min(MinY, OriginY + RectMinY);
                MaxX = Math.Max(MaxX, OriginX + RectMaxX);
                MaxY = Math.Max(MaxY, OriginY + RectMaxY);
            }

            return MaxX > MinX && MaxY > MinY;
        }

        public bool Covers(MapInfo Chunk)
        {
            for (int F = 0; F < Footprints.Count; F++)
            {
                if (Footprints[F].Chunk == Chunk)
                {
                    return true;
                }
            }

            return false;
        }

        public bool Contains(MapInfo Chunk, float LocalX, float LocalY)
        {
            if (Chunk == null || Chunk.MapMapContainer == null)
            {
                return false;
            }

            return ContainsWorld(Chunk.MapMapContainer.OffsetX + (double)LocalX, Chunk.MapMapContainer.OffsetY + (double)LocalY);
        }

        public ZoneFootprint Foot(MapInfo Chunk)
        {
            for (int F = 0; F < Footprints.Count; F++)
            {
                if (Footprints[F].Chunk == Chunk)
                {
                    return Footprints[F];
                }
            }

            return null;
        }
    }

}
