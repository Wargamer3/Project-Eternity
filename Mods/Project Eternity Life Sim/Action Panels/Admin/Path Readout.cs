using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Ground readings and number formats shared by the road and water readouts. Reads only loaded chunks, so a readout never loads one.
    static class PathReadout
    {
        // The ground height at a world point, from the loaded chunk under it.
        public static bool SampleGround(Vector2 Site, out float Height)
        {
            Height = 0f;
            WorldSlot Slot = WorldStream.Slot;
            if (Slot == null)
            {
                return false;
            }
            int X = Convert.ToInt32(MathF.Floor(Site.X / Slot.ChunkSize));
            int Y = Convert.ToInt32(MathF.Floor(Site.Y / Slot.ChunkSize));
            MapInfo Chunk;
            if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(X, Y), out Chunk) || Chunk.Heights == null)
            {
                return false;
            }
            Vector2 Local = Site - StructureWorld.OriginOf(Chunk);
            float SlopeX;
            float SlopeY;
            return Chunk.Heights.Sample(Local.X, Local.Y, out Height, out SlopeX, out SlopeY);
        }

        // A length in world units with its size in meters.
        public static string GetLength(float Units)
        {
            return Units.ToString("0") + " (" + (Units / PracticeMath.UnitsPerMeter).ToString("0.#") + " m)";
        }

        // The angle in degrees of a rise over a horizontal run.
        public static float GetDegrees(float Rise, float Run)
        {
            if (Run < .001f)
            {
                return 90f;
            }
            return MathHelper.ToDegrees(MathF.Atan(Math.Abs(Rise) / Run));
        }
    }
}
