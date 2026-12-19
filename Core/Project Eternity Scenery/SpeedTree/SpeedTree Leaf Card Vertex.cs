using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One of the four vertices the game gives a leaf drawn as a card (825F0A28): the leaf's center as position, the corner's tangent basis and texture coordinates,
    /// then the card's size, its pivot moved to the card's middle, its two angle offsets in radians, the leaf's angle index (the leaf's place in its level
    /// modulo the game's three leaf angles) and the corner, which the game's shader uses to open the card toward the camera.
    /// </summary>
    public sealed class SpeedTreeLeafCardVertex : SpeedTreeVertex
    {
        public Vector2 CardSize;
        public Vector2 CardPivot;
        public Vector2 CardAngles;
        public float LeafAngleIndex;
        public float Corner;
    }
}
