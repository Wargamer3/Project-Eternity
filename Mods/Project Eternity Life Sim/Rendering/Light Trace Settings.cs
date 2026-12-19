using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How hard LightVolumeTracer works: rays per bulb, per surface, and per voxel, bounces, and how much finer than the light volume its grid is.
    // Max adds lightmaps for a structure's models, with LightmapPaths paths per texel.
    public class LightTraceSettings
    {
        public static readonly LightTraceSettings Quality;
        public static readonly LightTraceSettings Ultra;
        public static readonly LightTraceSettings Max;

        public readonly string Name;
        // Saved in lighting files: 1 for Quality, 2 for Ultra, 3 for Max.
        public readonly int Level;
        public readonly int BulbSamples;
        public readonly int SurfaceRays;
        public readonly int GatherRays;
        public readonly int Bounces;
        // Cells per voxel along each axis, for structures. Dungeon walls are whole cells, so the dungeon uses half as many.
        public readonly int CellsPerVoxel;
        // 0 without lightmaps.
        public readonly int LightmapPaths;

        static LightTraceSettings()
        {
            Quality = new LightTraceSettings("Quality", 1, 16, 32, 128, 2, 2, 0);
            Ultra = new LightTraceSettings("Ultra", 2, 64, 128, 512, 4, 3, 0);
            Max = new LightTraceSettings("Max", 3, 64, 128, 512, 4, 3, 512);
        }

        public LightTraceSettings(string Name, int Level, int BulbSamples, int SurfaceRays, int GatherRays, int Bounces, int CellsPerVoxel, int LightmapPaths)
        {
            this.LightmapPaths = LightmapPaths;
            this.Name = Name;
            this.Level = Level;
            this.BulbSamples = BulbSamples;
            this.SurfaceRays = SurfaceRays;
            this.GatherRays = GatherRays;
            this.Bounces = Bounces;
            this.CellsPerVoxel = CellsPerVoxel;
        }
    }

    // The sun moves, so its direct light stays real time. What it bounces indoors is baked for four hours of the day and blended at run time.
    public static class BakedSun
    {
        public const int KeyCount = 4;

        static readonly float[] ArrayKeyHour;

        static BakedSun()
        {
            ArrayKeyHour = new float[] { 7.5f, 10.5f, 13.5f, 16.5f };
        }

        public static Vector3 KeyDirection(int Key)
        {
            return CelestialBodies.GetSunDirection(ArrayKeyHour[Key]);
        }

        // Blends the two keys around the sun's hour. Below the horizon, nothing bounces.
        public static Vector4 Weights(Vector3 Sun)
        {
            if (Sun.Y <= 0f)
            {
                return Vector4.Zero;
            }

            // CelestialBodies.GetSunDirection turns around the sky at 15 degrees per hour, starting from the east at six.
            float Hour = MathF.Atan2(Sun.Z, Sun.X) / MathHelper.Pi * 12f + 6f;
            float[] ArrayWeight = new float[KeyCount];
            if (Hour <= ArrayKeyHour[0])
            {
                ArrayWeight[0] = 1f;
            }
            else if (Hour >= ArrayKeyHour[KeyCount - 1])
            {
                ArrayWeight[KeyCount - 1] = 1f;
            }
            else
            {
                for (int K = 0; K < KeyCount - 1; K++)
                {
                    if (Hour >= ArrayKeyHour[K] && Hour <= ArrayKeyHour[K + 1])
                    {
                        float Along = (Hour - ArrayKeyHour[K]) / (ArrayKeyHour[K + 1] - ArrayKeyHour[K]);
                        ArrayWeight[K] = 1f - Along;
                        ArrayWeight[K + 1] = Along;
                    }
                }
            }

            return new Vector4(ArrayWeight[0], ArrayWeight[1], ArrayWeight[2], ArrayWeight[3]);
        }
    }
}
