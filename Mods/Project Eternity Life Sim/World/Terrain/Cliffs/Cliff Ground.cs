using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground, its paint and its rivers in and around the chunks whose banks are faced, read at places of the world.
    internal sealed class CliffGround
    {
        // A place this close to a river, in units, looks down on its water.
        private const float RiverReach = 704f;
        internal const float NoWater = -100000f;

        private readonly WorldSlot Slot;
        private readonly Dictionary<Point, MapInfo> DicChunkByCell;
        internal readonly Vector2 Low;
        internal readonly Vector2 High;

        internal CliffGround(WorldSlot Slot, ICollection<Point> ListCell)
        {
            this.Slot = Slot;
            DicChunkByCell = new Dictionary<Point, MapInfo>();
            Low = new Vector2(float.MaxValue);
            High = new Vector2(float.MinValue);
            foreach (Point Cell in ListCell)
            {
                Low = Vector2.Min(Low, new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize);
                High = Vector2.Max(High, new Vector2(Cell.X + 1, Cell.Y + 1) * Slot.ChunkSize);
                for (int N = 0; N < 9; N++)
                {
                    AddChunk(new Point(Cell.X + N % 3 - 1, Cell.Y + N / 3 - 1));
                }
            }
        }

        private void AddChunk(Point Cell)
        {
            if (DicChunkByCell.ContainsKey(Cell) || !Slot.Holds(Cell.X, Cell.Y))
            {
                return;
            }

            MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            if (Chunk.Heights != null && Chunk.Kind == GroundKind.Heightmap)
            {
                DicChunkByCell.Add(Cell, Chunk);
            }
        }

        // The chunk at a place, and the place in the frame of its ground. Null past the loaded ground.
        private MapInfo GetChunk(float X, float Z, out Vector2 Local)
        {
            Point Cell = new Point(Convert.ToInt32(MathF.Floor(X / Slot.ChunkSize)), Convert.ToInt32(MathF.Floor(Z / Slot.ChunkSize)));
            Local = new Vector2(X - Cell.X * Slot.ChunkSize, Z - Cell.Y * Slot.ChunkSize);
            MapInfo Chunk;
            DicChunkByCell.TryGetValue(Cell, out Chunk);
            return Chunk;
        }

        internal float GetHeight(float X, float Z)
        {
            MapInfo Chunk = GetChunk(X, Z, out Vector2 Local);
            if (Chunk == null)
            {
                return 0f;
            }

            Chunk.Heights.Sample(Local.X, Local.Y, out float Height, out _, out _);
            return Height;
        }

        // How far apart the samples of the ground are.
        internal float GetSpacing(float X, float Z)
        {
            MapInfo Chunk = GetChunk(X, Z, out _);
            if (Chunk == null)
            {
                return Slot.Spacing;
            }

            return Chunk.Heights.Spacing;
        }

        // How much of the ground is painted as rock.
        internal float GetRock(float X, float Z)
        {
            MapInfo Chunk = GetChunk(X, Z, out Vector2 Local);
            if (Chunk == null)
            {
                return 0f;
            }

            return Chunk.Heights.ReadPaint(Local.X, Local.Y).Z;
        }

        // What the ground shows beside a wall, where grass stands for the rock.
        internal Vector4 GetShownPaint(float X, float Z)
        {
            MapInfo Chunk = GetChunk(X, Z, out Vector2 Local);
            if (Chunk == null)
            {
                return new Vector4(1f, 0f, 0f, 0f);
            }

            Vector4 Paint = Chunk.Heights.ReadPaint(Local.X, Local.Y);
            return new Vector4(Paint.X + Paint.Z, Paint.Y, 0f, Paint.W);
        }

        // The normal the ground is shaded with, between its samples.
        internal Vector3 GetNormal(float X, float Z)
        {
            MapInfo Chunk = GetChunk(X, Z, out Vector2 Local);
            if (Chunk == null)
            {
                return Vector3.Up;
            }

            HeightField Field = Chunk.Heights;
            float Column = Local.X / Field.Spacing;
            float Row = Local.Y / Field.Spacing;
            int Left = Math.Clamp(Convert.ToInt32(MathF.Floor(Column)), 0, Field.SamplesX - 2);
            int Down = Math.Clamp(Convert.ToInt32(MathF.Floor(Row)), 0, Field.SamplesZ - 2);
            Vector3 Near = Vector3.Lerp(Field.DrawVertices[Field.Index(Left, Down)].Normal, Field.DrawVertices[Field.Index(Left + 1, Down)].Normal, Column - Left);
            Vector3 Far = Vector3.Lerp(Field.DrawVertices[Field.Index(Left, Down + 1)].Normal, Field.DrawVertices[Field.Index(Left + 1, Down + 1)].Normal, Column - Left);
            return Vector3.Normalize(Vector3.Lerp(Near, Far, Row - Down));
        }

        // The level of the river beside a place, or NoWater.
        internal float GetWaterLevel(float X, float Z)
        {
            float Nearest = RiverReach;
            float WaterLevel = NoWater;
            foreach (KeyValuePair<Point, MapInfo> ChunkEntry in DicChunkByCell)
            {
                Vector2 Local = new Vector2(X - ChunkEntry.Key.X * Slot.ChunkSize, Z - ChunkEntry.Key.Y * Slot.ChunkSize);
                foreach (WaterVolume Volume in ChunkEntry.Value.Water)
                {
                    if (Volume == null || Volume.Course == null || !IsNear(Volume.Course, Local))
                    {
                        continue;
                    }

                    float Distance = Volume.Course.Distance(Local, out float Level, out _);
                    if (Distance < Nearest)
                    {
                        Nearest = Distance;
                        WaterLevel = Level;
                    }
                }
            }

            return WaterLevel;
        }

        private static bool IsNear(RiverCourse Course, Vector2 Local)
        {
            return Local.X > Course.Minimum.X - RiverReach && Local.Y > Course.Minimum.Y - RiverReach
                && Local.X < Course.Maximum.X + RiverReach && Local.Y < Course.Maximum.Y + RiverReach;
        }
    }
}
