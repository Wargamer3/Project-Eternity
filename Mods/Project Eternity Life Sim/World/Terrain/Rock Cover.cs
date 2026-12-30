using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whether a place dug into the ground has rock over it. Looking up from the place, the column stays in the open air of the cuts
    // until it leaves the ground: a tunnel meets solid rock on the way, an open trench or shaft does not. Rock keeps the rain, the
    // wind and the sky off, as a roof does.
    public static class RockCover
    {
        // How far apart the samples of the column are, smaller than the thinnest rock a tunnel leaves under the surface.
        const float SampleStep = 4f;
        // The sky rays: straight up, then rings at 60 and 30 degrees over the horizon. Each counts as much as it faces up, as the sky
        // light falls on a floor.
        const int RingSize = 8;
        const float RayStep = 6f;
        const float RayReach = 512f;
        static readonly List<Vector3> ListSkyRay = CreateSkyRays();

        // LocalX and LocalY are the chunk's ground plane, Height is up, as a character's position holds them.
        public static bool IsUnderRock(MapInfo Chunk, float LocalX, float LocalY, float Height)
        {
            if (Chunk == null || Chunk.Kind != GroundKind.Heightmap || Chunk.Heights == null)
            {
                return false;
            }

            HeightField Field = Chunk.Heights;
            TerrainExcavation Excavation = Field.Excavation;
            if (Excavation == null || !Excavation.Affects(LocalX, LocalY, LocalX, LocalY))
            {
                return false;
            }

            float Surface;
            float SlopeX;
            float SlopeY;
            if (!Field.Sample(LocalX, LocalY, out Surface, out SlopeX, out SlopeY) || Height >= Surface)
            {
                return false;
            }

            for (float SampleHeight = Height; SampleHeight < Surface; SampleHeight += SampleStep)
            {
                if (Excavation.GetDensity(Field, new Vector3(LocalX, SampleHeight, LocalY)) < 0f)
                {
                    return true;
                }
            }

            return false;
        }

        // The share of the sky the rock hides from a place in the chunk, from the grid its cuts keep: 0 away from them.
        public static float GetHiddenSky(MapInfo Chunk, float LocalX, float LocalY, float Height)
        {
            if (Chunk == null || Chunk.Kind != GroundKind.Heightmap || Chunk.Heights == null || Chunk.Heights.Excavation == null)
            {
                return 0f;
            }

            return Chunk.Heights.Excavation.SampleHiddenSky(Chunk.Heights, new Vector3(LocalX, Height, LocalY));
        }

        // As GetHiddenSky, for a place on the world's ground plane, in the frame the chunks' offsets use.
        public static float GetHiddenSkyAt(float WorldX, float WorldZ, float Height)
        {
            MapInfo Chunk = FindChunk(WorldX, WorldZ);
            if (Chunk == null)
            {
                return 0f;
            }

            return GetHiddenSky(Chunk, WorldX - Chunk.MapMapContainer.OffsetX, WorldZ - Chunk.MapMapContainer.OffsetY, Height);
        }

        // Whether the ground is dug anywhere under the box, whose X and Y are the world's ground plane. Nowhere else can rock hide the sky.
        public static bool IsDugUnder(BoundingBox Bounds)
        {
            if (ChunkCross.Maps == null)
            {
                return false;
            }

            foreach (MapInfo Chunk in ChunkCross.Maps)
            {
                if (Chunk == null || Chunk.Heights == null || Chunk.Heights.Excavation == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                float X = Chunk.MapMapContainer.OffsetX;
                float Y = Chunk.MapMapContainer.OffsetY;
                if (Bounds.Max.X >= X && Bounds.Max.Y >= Y && Bounds.Min.X <= X + Chunk.MapMapContainer.SpanX && Bounds.Min.Y <= Y + Chunk.MapMapContainer.SpanY)
                {
                    return true;
                }
            }

            return false;
        }

        // As IsUnderRock, for a place on the world's ground plane, in the frame the chunks' offsets use.
        public static bool IsUnderRockAt(float WorldX, float WorldZ, float Height)
        {
            MapInfo Chunk = FindChunk(WorldX, WorldZ);
            if (Chunk == null)
            {
                return false;
            }

            return IsUnderRock(Chunk, WorldX - Chunk.MapMapContainer.OffsetX, WorldZ - Chunk.MapMapContainer.OffsetY, Height);
        }

        // The loaded chunk under the place, or null.
        static MapInfo FindChunk(float WorldX, float WorldZ)
        {
            return ChunkCross.At(WorldX, WorldZ);
        }

        // Whether a place in the chunk is open air: over the ground, or inside its cuts. Where no chunk is loaded, it is air.
        public static bool IsAir(MapInfo Chunk, float LocalX, float LocalY, float Height)
        {
            if (Chunk == null || Chunk.Kind != GroundKind.Heightmap || Chunk.Heights == null)
            {
                return true;
            }

            HeightField Field = Chunk.Heights;
            float Surface;
            float SlopeX;
            float SlopeY;
            Field.Sample(MathHelper.Clamp(LocalX, 0, (Field.SamplesX - 1) * Field.Spacing), MathHelper.Clamp(LocalY, 0, (Field.SamplesZ - 1) * Field.Spacing), out Surface, out SlopeX, out SlopeY);
            if (Height >= Surface)
            {
                return true;
            }

            return Field.Excavation != null && GetClearance(Field.Excavation, new Vector3(LocalX, Height, LocalY)) > 0f;
        }

        static List<Vector3> CreateSkyRays()
        {
            List<Vector3> ListRay = new List<Vector3>();
            ListRay.Add(Vector3.Up);
            AddRing(ListRay, MathHelper.ToRadians(60f));
            AddRing(ListRay, MathHelper.ToRadians(30f));
            return ListRay;
        }

        static void AddRing(List<Vector3> ListRay, float Elevation)
        {
            for (int R = 0; R < RingSize; R++)
            {
                float Heading = MathHelper.TwoPi * (R + .5f) / RingSize;
                ListRay.Add(new Vector3(MathF.Cos(Heading) * MathF.Cos(Elevation), MathF.Sin(Elevation), MathF.Sin(Heading) * MathF.Cos(Elevation)));
            }
        }

        // The share of the sky the rock hides from a place on the dug walls, in the field's frame: 0 where every ray climbs out of the
        // cuts into the open, 1 where the rock stops them all.
        public static float TraceHiddenSky(HeightField Field, Vector3 Position)
        {
            float Seen = 0f;
            float Whole = 0f;
            foreach (Vector3 SkyRay in ListSkyRay)
            {
                Whole += SkyRay.Y;
                if (ReachesSky(Field, Position, SkyRay))
                {
                    Seen += SkyRay.Y;
                }
            }

            return 1f - Seen / Whole;
        }

        static bool ReachesSky(HeightField Field, Vector3 Position, Vector3 SkyRay)
        {
            float Limit = (Field.SamplesX - 1) * Field.Spacing;
            float Travel = RayStep;
            while (Travel < RayReach)
            {
                Vector3 Point = Position + SkyRay * Travel;
                float Surface;
                float SlopeX;
                float SlopeZ;
                Field.Sample(MathHelper.Clamp(Point.X, 0, Limit), MathHelper.Clamp(Point.Z, 0, (Field.SamplesZ - 1) * Field.Spacing), out Surface, out SlopeX, out SlopeZ);
                if (Point.Y >= Surface)
                {
                    return true;
                }

                float Clearance = GetClearance(Field.Excavation, Point);
                if (Clearance <= 0f)
                {
                    return false;
                }

                Travel += Math.Max(RayStep, Clearance);
            }

            return false;
        }

        // How far the point is from the rock at least, inside the cuts. 0 or less in the rock.
        static float GetClearance(TerrainExcavation Excavation, Vector3 Point)
        {
            float Clearance = 0f;
            foreach (TerrainCut Cut in Excavation.ListCuts)
            {
                // A cavern's distance is measured stretched upright, so its height share keeps the step short of the rock.
                Clearance = Math.Max(Clearance, -Cut.Distance(Point) * Math.Min(1f, Cut.HeightShare));
            }

            return Clearance;
        }
    }
}
