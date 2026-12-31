using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One island of a dungeon floor in the open sky: round, with a rim that winds in and out. Every length is in cells of the floor.
    public sealed class SkyIsland
    {
        // How much the rim winds, for wide bays and for small ones, as a share of the reach.
        const float BayShare = 0.17f;
        const float NotchShare = 0.05f;
        // How many bays and notches go around it, about.
        const float BayCount = 0.9f;
        const float NotchCount = 3.1f;

        public readonly Vector2 Center;
        // From its middle to its rim, on average.
        public readonly float Reach;
        // How far over the floor's own level it hangs, in meters.
        public readonly float Lift;
        // Each island has its own part of the endless waves of the rim.
        readonly float Drift;

        public SkyIsland(Vector2 Center, float Reach, float Lift, int Hash)
        {
            this.Center = Center;
            this.Reach = Reach;
            this.Lift = Lift;
            Drift = Hash % 4096;
        }

        // How far its rim ever is from its middle.
        public static float GetFarthestReach(float Reach)
        {
            return Reach * (1f + BayShare + NotchShare);
        }

        // How far the rim is from the middle in a direction one unit long.
        public float GetRim(Vector2 Direction)
        {
            float Bays = LandNoise.Get(Direction.X * BayCount + Drift, Direction.Y * BayCount + 0.5f);
            float Notches = LandNoise.Get(Direction.X * NotchCount + Drift + 0.5f, Direction.Y * NotchCount + 37.5f);
            return Reach * (1f + MathHelper.Clamp(Bays * 1.4f, -1f, 1f) * BayShare + MathHelper.Clamp(Notches * 1.4f, -1f, 1f) * NotchShare);
        }

        // How far inside the rim a point is. Under 0 past it.
        public float GetInside(Vector2 Point)
        {
            Vector2 FromCenter = Point - Center;
            float Distance = FromCenter.Length();
            if (Distance < 0.001f)
            {
                return Reach;
            }

            return GetRim(FromCenter / Distance) - Distance;
        }
    }
}
