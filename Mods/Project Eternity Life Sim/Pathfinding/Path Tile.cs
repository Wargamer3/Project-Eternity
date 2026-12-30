using System;
using System.Collections.Generic;
using DotRecast.Detour;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One square of the shared mesh, with its place in the world.
    /// </summary>
    public sealed class PathTile
    {
        public const int SideCells = 32;
        public const float Side = SideCells * NavMeshLimits.CellSize;

        public readonly int X;
        public readonly int Y;
        // Ladders that start or end in the tile.
        public readonly List<NavOffMeshLink> ListLink;
        // Where the mesh keeps it, 0 when nothing can be walked on there.
        public long MeshRef;
        // What the mesh keeps, null when nothing can be walked on there.
        public DtMeshData Baked;
        // Goes up each time something changes on the tile. The mesh shows it as it was at BakedChange.
        private int ChangeCount;
        private int BakedChange;

        public PathTile(int X, int Y)
        {
            this.X = X;
            this.Y = Y;
            ListLink = new List<NavOffMeshLink>();
            ChangeCount = 1;
        }

        public static int GetIndex(float WorldPosition)
        {
            return Convert.ToInt32(Math.Floor(WorldPosition / Side));
        }

        public static long GetKey(int X, int Y)
        {
            return WorldStream.Key(X, Y);
        }

        public Vector2 GetCenter()
        {
            return new Vector2((X + .5f) * Side, (Y + .5f) * Side);
        }

        public Vector2 GetLowest()
        {
            return new Vector2(X * Side, Y * Side);
        }

        public Vector2 GetHighest()
        {
            return new Vector2((X + 1) * Side, (Y + 1) * Side);
        }

        // Whether this route goes over the tile or along its edge. Shift goes from the space of the route to that of the world.
        public bool IsUnder(List<PathSegment> ListSegment, Vector2 Shift)
        {
            foreach (PathSegment RouteSegment in ListSegment)
            {
                for (int P = 0; P < RouteSegment.Polyline.Count; P++)
                {
                    Vector3 From = RouteSegment.Polyline[Math.Max(0, P - 1)];
                    Vector3 To = RouteSegment.Polyline[P];
                    if (IsCrossed(new Vector2(From.X, From.Y) + Shift, new Vector2(To.X, To.Y) + Shift))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The tile and the line are apart when a line between them separates them: along a side of the tile, or along the line itself.
        private bool IsCrossed(Vector2 From, Vector2 To)
        {
            float Reach = Side * .5f + NavMeshLimits.CellSize;
            Vector2 Offset = (From + To) * .5f - GetCenter();
            Vector2 Half = (To - From) * .5f;
            float HalfAcross = Math.Abs(Half.X);
            float HalfAlong = Math.Abs(Half.Y);
            if (Math.Abs(Offset.X) > Reach + HalfAcross || Math.Abs(Offset.Y) > Reach + HalfAlong)
            {
                return false;
            }

            return Math.Abs(Offset.X * Half.Y - Offset.Y * Half.X) <= Reach * (HalfAcross + HalfAlong);
        }

        public void NoteChange()
        {
            ChangeCount++;
        }

        public int GetChangeCount()
        {
            return ChangeCount;
        }

        public void NoteBaked(int Change)
        {
            BakedChange = Change;
        }

        // Whether the mesh already shows the tile as it was at this change, or later.
        public bool WasBakedSince(int Change)
        {
            return BakedChange >= Change;
        }

        public bool WasEverBaked()
        {
            return BakedChange > 0;
        }

        public bool IsCurrent()
        {
            return BakedChange == ChangeCount;
        }
    }
}
