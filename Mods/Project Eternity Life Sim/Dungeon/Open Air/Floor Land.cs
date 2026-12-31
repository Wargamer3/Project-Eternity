using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground of a dungeon floor under the open sky.
    public abstract class FloorLand : LandSurface
    {
        // How far past the ground people walk on the point lies, in meters.
        public abstract float GetEdge(float X, float Y);

        // From 0 where only grass grows to 1 for bare earth.
        public abstract float GetBareShare(float X, float Y);

        // How far the point is from the sea, in meters. Under 0 in it.
        public abstract float GetInland(float X, float Y);

        // What the ground is on a square with its middle there, for sides this long.
        public abstract HeightField.Covers GetCover(float X, float Y, float Side);
    }
}
