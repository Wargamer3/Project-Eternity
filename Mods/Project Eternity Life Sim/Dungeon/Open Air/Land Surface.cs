using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Land around an open dungeon floor, or the floor's own. Points are in the floor's units, from its first corner.
    public abstract class LandSurface
    {
        // In units, over the bottom of the world's sea.
        public abstract float GetHeight(float X, float Y);

        // Grass, bare earth, rock and snow, for a point this high on a slope this steep.
        public abstract Vector4 GetPaint(float X, float Y, float Height, float Slope);
    }
}
