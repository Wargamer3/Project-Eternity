using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How people say where something is, such as 40 meters to the north-east.
    public static class WorldDirections
    {
        private const int HeadingCount = 8;

        private static readonly string[] ArrayHeading = new string[] { "east", "south-east", "south", "south-west", "west", "north-west", "north", "north-east" };

        // Offset: in the units of the world, whose Y goes south. IsTrue: false for someone who gets it the wrong way around.
        public static string GetText(Vector2 Offset, bool IsTrue)
        {
            if (!IsTrue)
            {
                Offset = -Offset;
            }

            int Heading = Convert.ToInt32(MathF.Round(MathF.Atan2(Offset.Y, Offset.X) / MathHelper.TwoPi * HeadingCount));
            int Meters = Convert.ToInt32(MathF.Round(Offset.Length() / PracticeMath.UnitsPerMeter));
            return Meters + " meters to the " + ArrayHeading[(Heading + HeadingCount) % HeadingCount];
        }
    }
}
