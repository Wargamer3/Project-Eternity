using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CursorInput
    {
        MouseState PreviousMouse;
        bool HasMouse;
        public bool UsingMouse { get; private set; }

        public bool Update(MouseState Mouse, bool DirectionalInput)
        {
            bool Moved = HasMouse && (Mouse.X != PreviousMouse.X || Mouse.Y != PreviousMouse.Y);
            PreviousMouse = Mouse;
            HasMouse = true;
            if (DirectionalInput)
            {
                UsingMouse = false;
                return false;
            }

            if (Moved)
            {
                UsingMouse = true;
            }

            return Moved;
        }
    }

    public sealed class WorldCursor
    {
        // Cursor coordinates use render axes (Y up), unlike character simulation positions.
        public Vector3 WorldPosition { get; private set; }
        public MapInfo CurrentMapInfo { get; private set; }
        public LifeSimMap ActiveMap
        {
            get
            {
                if (CurrentMapInfo == null || CurrentMapInfo.MapMapContainer == null)
                {
                    return null;
                }
                else
                {
                    return CurrentMapInfo.MapMapContainer.ActiveMap;
                }
            }
        }

        public Vector3 LocalPosition => WorldPosition - ChunkOrigin.Shift(CurrentMapInfo);

        public WorldCursor(MapInfo Map, Vector3 LocalPosition)
        {
            Place(Map, LocalPosition);
        }

        public void Place(MapInfo Map, Vector3 LocalPosition)
        {
            CurrentMapInfo = Map;
            SetLocalPosition(LocalPosition);
        }

        public void SetLocalPosition(Vector3 Position)
        {
            WorldPosition = Position + ChunkOrigin.Shift(CurrentMapInfo);
        }

        public bool TrySnapToSurface(float MaximumDrop)
        {
            if (!ChunkSurfaceQuery.TryBelow(CurrentMapInfo, WorldPosition, MaximumDrop, out ChunkSurfaceHit Hit))
            {
                return false;
            }

            WorldPosition = Hit.WorldPosition;
            return true;
        }

        public bool TryCross(float LocalX, float LocalY, float Height)
        {
            if (!ChunkCross.Outside(CurrentMapInfo, LocalX, LocalY))
            {
                return false;
            }

            Vector3 Shift = ChunkOrigin.Shift(CurrentMapInfo);
            return MoveTo(LocalX + Shift.X, LocalY + Shift.Z, Height);
        }

        public bool MoveTo(float WorldX, float WorldY, float Height)
        {
            MapInfo Next = ChunkCross.At(WorldX, WorldY);
            if (Next == null || Next.MapMapContainer == null)
            {
                return false;
            }

            if (Next != CurrentMapInfo && Next.Kind == GroundKind.Grid && Next.MapMapContainer.ActiveMap == null)
            {
                return false;
            }

            CurrentMapInfo = Next;
            WorldPosition = new Vector3(WorldX, Height, WorldY);
            return true;
        }
    }

    public static class MapCursor
    {
        public const float Speed = 160f;
        const float StandDrop = 100000f;

        public static bool TryPickPerson(IList<MapInfo> Chunks, Ray Ray, float MaximumDistance, out PlayerCharacter Person, out ChunkSurfaceHit Hit)
        {
            return TryPickPerson(Chunks, Ray, MaximumDistance, out Person, out Hit, int.MaxValue);
        }

        internal static bool TryPickPerson(IList<MapInfo> Chunks, Ray Ray, float MaximumDistance, out PlayerCharacter Person, out ChunkSurfaceHit Hit, int HighestFloor)
        {
            Ray = ChunkSurfaceQuery.ValidatedRay(Ray, MaximumDistance);
            Person = null;
            Hit = new ChunkSurfaceHit();
            if (Chunks == null)
            {
                return false;
            }

            float BestDistance = MaximumDistance;
            foreach (MapInfo ActiveChunk in Chunks)
            {
                if (ActiveChunk == null)
                {
                    continue;
                }

                foreach (PlayerCharacter ActivePerson in ActiveChunk.People)
                {
                    if (ActivePerson == null || ActivePerson.Life.Away.Busy || ActivePerson.Combat.HiddenFromBattle || BuildFloor.Index(ActivePerson.Position.Z) > HighestFloor)
                    {
                        continue;
                    }

                    Vector3 Feet = ChunkOrigin.ModelWorld(ActivePerson.Position, ChunkOrigin.Shift(ActiveChunk));
                    // Match the current character physics cylinder's enclosing box.
                    Vector3 Footprint = new Vector3(PhysicsManager.CharacterRadius, 0f, PhysicsManager.CharacterRadius);
                    BoundingBox Bounds = new BoundingBox(Feet - Footprint, Feet + Footprint + Vector3.Up * PhysicsManager.CharacterLength);
                    float? Distance = Ray.Intersects(Bounds);
                    if (Distance.HasValue && Distance.Value <= BestDistance)
                    {
                        BestDistance = Distance.Value;
                        Person = ActivePerson;
                        Hit = new ChunkSurfaceHit(ActiveChunk, Feet, Vector3.Up, BestDistance);
                    }
                }
            }

            return Person != null;
        }

        public static VertexPositionColor[] CreateColumnVertices()
        {
            VertexPositionColor[] ArrayVertices = new VertexPositionColor[24];
            Color Tint = new Color(0, 220, 255, 55);
            Vector3[] ArrayCorners =
            {
                new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f),
                new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f)
            };
            for (int C = 0; C < ArrayCorners.Length; C++)
            {
                Vector3 A = ArrayCorners[C];
                Vector3 B = ArrayCorners[(C + 1) % ArrayCorners.Length];
                int Index = C * 6;
                ArrayVertices[Index] = new VertexPositionColor(A, Tint);
                ArrayVertices[Index + 1] = new VertexPositionColor(B, Tint);
                ArrayVertices[Index + 2] = new VertexPositionColor(A + Vector3.Up, Tint);
                ArrayVertices[Index + 3] = new VertexPositionColor(B, Tint);
                ArrayVertices[Index + 4] = new VertexPositionColor(B + Vector3.Up, Tint);
                ArrayVertices[Index + 5] = new VertexPositionColor(A + Vector3.Up, Tint);
            }

            return ArrayVertices;
        }

        public static bool TryScreenRay(Viewport Viewport, Matrix View, Matrix Projection, Vector2 Pixel, out Ray Ray, out float Distance)
        {
            Ray = new Ray();
            Distance = 0f;
            if (Viewport.Width <= 0 || Viewport.Height <= 0 || !Viewport.Bounds.Contains(Pixel))
            {
                return false;
            }

            Vector3 Near = WorldAnchor.Absolute(Viewport.Unproject(new Vector3(Pixel, Viewport.MinDepth), Projection, View, Matrix.Identity));
            Vector3 Far = WorldAnchor.Absolute(Viewport.Unproject(new Vector3(Pixel, Viewport.MaxDepth), Projection, View, Matrix.Identity));
            Vector3 Direction = Far - Near;
            Distance = Direction.Length();
            if (!float.IsFinite(Distance) || Distance <= 0f)
            {
                throw new ArgumentException("Picking requires an invertible camera view and projection.");
            }

            Ray = new Ray(Near, Direction / Distance);
            return true;
        }

        public static bool TryPick(IList<MapInfo> Chunks, Ray Ray, float Distance, int? ConstructionFloor, out ChunkSurfaceHit Hit)
        {
            return TryPick(Chunks, Ray, Distance, ConstructionFloor, false, out Hit);
        }

        // With Solids, the nearest prop, wall or trunk blocks the ray and the hit is moved to where a character would stand for it.
        public static bool TryPick(IList<MapInfo> Chunks, Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            return TryPick(Chunks, Ray, Distance, ConstructionFloor, Solids, false, out Hit);
        }

        internal static bool TryPick(IList<MapInfo> Chunks, Ray Ray, float Distance, int? ConstructionFloor, bool Solids, bool SurfacePlacement, out ChunkSurfaceHit Hit)
        {
            bool Found = TryPickSurface(Chunks, Ray, Distance, ConstructionFloor, out Hit);
            if (!Solids)
            {
                return Found;
            }
            float MaximumDistance = Distance;
            if (Found)
            {
                MaximumDistance = Hit.Distance;
            }
            if (!ChunkSolidQuery.TryRay(Chunks, Ray, MaximumDistance, ConstructionFloor.GetValueOrDefault(), SurfacePlacement, out ChunkSurfaceHit Solid))
            {
                return Found;
            }

            if (SurfacePlacement && Solid.Furniture != null && BuildCatalog.PlacementOcclusion(Solid.Furniture.Model) != null)
            {
                Hit = Solid;
                return true;
            }
            Hit = StandAt(Solid, ConstructionFloor);
            return true;
        }

        static ChunkSurfaceHit StandAt(ChunkSurfaceHit Solid, int? ConstructionFloor)
        {
            if (Solid.Normal.Y > 0.5f && Solid.Building != null && (Solid.Building.Kind == BuildingKind.Floor || Solid.Building.Kind == BuildingKind.Stairs))
            {
                return Solid;
            }

            Vector3 Point = Solid.WorldPosition;
            Vector3 Across = new Vector3(Solid.Normal.X, 0f, Solid.Normal.Z);
            if (Across.LengthSquared() > 0.000001f)
            {
                // Step inside furniture so its footprint still owns the point; step out of walls and trunks to stand in front of them.
                float PointAdjustment;

                if (Solid.Furniture != null)
                {
                    PointAdjustment = 0.5f;
                }
                else
                {
                    PointAdjustment = -0.5f;
                }

                Point -= Vector3.Normalize(Across) * (PointAdjustment);
            }

            if (ConstructionFloor.HasValue)
            {
                Point.Y = BuildFloor.Surface(ConstructionFloor.Value);
                return new ChunkSurfaceHit(Solid.Chunk, Point, Vector3.Up, Solid.Distance, Solid.Furniture, Solid.Building);
            }

            if (ChunkSurfaceQuery.TryBelow(Solid.Chunk, Point, StandDrop, out ChunkSurfaceHit Ground))
            {
                return new ChunkSurfaceHit(Solid.Chunk, Ground.WorldPosition, Ground.Normal, Solid.Distance, Solid.Furniture, Solid.Building);
            }

            return new ChunkSurfaceHit(Solid.Chunk, Point, Solid.Normal, Solid.Distance, Solid.Furniture, Solid.Building);
        }

        static bool TryPickSurface(IList<MapInfo> Chunks, Ray Ray, float Distance, int? ConstructionFloor, out ChunkSurfaceHit Hit)
        {
            if (!ConstructionFloor.HasValue)
            {
                return ChunkSurfaceQuery.TryRay(Chunks, Ray, Distance, out Hit);
            }

            if (ConstructionFloor.Value < 0 || ConstructionFloor.Value > BuildFloor.Highest)
            {
                throw new ArgumentOutOfRangeException(nameof(ConstructionFloor));
            }

            Hit = new ChunkSurfaceHit();
            Ray = ChunkSurfaceQuery.ValidatedRay(Ray, Distance);
            float Height = BuildFloor.Surface(ConstructionFloor.Value);
            if (Math.Abs(Ray.Direction.Y) < 0.000001f)
            {
                return false;
            }

            float Along = (Height - Ray.Position.Y) / Ray.Direction.Y;
            if (Along < 0f || Along > Distance || Chunks == null)
            {
                return false;
            }

            Vector3 Point = Ray.Position + Ray.Direction * Along;
            foreach (MapInfo ActiveChunk in Chunks)
            {
                MapContainer Bounds;
                if (ActiveChunk == null)
                {
                    Bounds = null;
                }
                else
                {
                    Bounds = ActiveChunk.MapMapContainer;
                }
                if (Bounds != null && Point.X >= Bounds.OffsetX && Point.Z >= Bounds.OffsetY && Point.X < Bounds.OffsetX + Bounds.SpanX && Point.Z < Bounds.OffsetY + Bounds.SpanY)
                {
                    Hit = new ChunkSurfaceHit(ActiveChunk, Point, Vector3.Up, Along);
                    return true;
                }
            }

            return false;
        }

        public static float TileOf(LifeSimMap Map)
        {
            if (Map != null && Map.TileSize.X > 0)
            {
                return Map.TileSize.X;
            }

            return 32f;
        }

        public static Vector3 Slide(Vector3 Cursor, float Delta, bool Up, bool Down, bool Left, bool Right)
        {
            float Step = Speed * Delta;
            if (Up)
            {
                Cursor.Z -= Step;
            }
            else if (Down)
            {
                Cursor.Z += Step;
            }

            if (Left)
            {
                Cursor.X -= Step;
            }
            else if (Right)
            {
                Cursor.X += Step;
            }

            return Cursor;
        }

        public static Vector3 Clamp(Vector3 Ground, LifeSimMap Map, float Tile)
        {
            if (Map == null)
            {
                return Ground;
            }

            float MaxX;
            if (Map.MapSize.X > 0)
            {
                MaxX = Map.MapSize.X * Tile - 0.01f;
            }
            else
            {
                MaxX = 0f;
            }
            float MaxY;
            if (Map.MapSize.Y > 0)
            {
                MaxY = Map.MapSize.Y * Tile - 0.01f;
            }
            else
            {
                MaxY = 0f;
            }
            if (Ground.X < 0f)
            {
                Ground.X = 0f;
            }
            else if (Ground.X > MaxX)
            {
                Ground.X = MaxX;
            }

            if (Ground.Y < 0f)
            {
                Ground.Y = 0f;
            }
            else if (Ground.Y > MaxY)
            {
                Ground.Y = MaxY;
            }

            return Ground;
        }

        public static Vector3 ClampToChunk(Vector3 Ground, MapInfo Info, float Tile)
        {
            if (Info == null || Info.MapMapContainer == null)
            {
                return Ground;
            }

            MapContainer Chunk = Info.MapMapContainer;
            if (Chunk.SpanX <= 0f || Chunk.SpanY <= 0f)
            {
                return Clamp(Ground, Chunk.ActiveMap, Tile);
            }

            Ground.X = MathHelper.Clamp(Ground.X, 0f, MathHelper.Max(0f, Chunk.SpanX - 0.01f));
            Ground.Y = MathHelper.Clamp(Ground.Y, 0f, MathHelper.Max(0f, Chunk.SpanY - 0.01f));
            return Ground;
        }

        public static void ShowTile(LifeSimMap Map, Vector3 Ground, float Tile)
        {
            if (Map == null)
            {
                return;
            }

            Vector3 Origin = new Vector3(Ground.X - Tile * 0.5f, Ground.Y - Tile * 0.5f, 0f);
            Map.CursorPosition = Origin;
            Map.CursorPositionVisible = Origin;
        }
    }
}
