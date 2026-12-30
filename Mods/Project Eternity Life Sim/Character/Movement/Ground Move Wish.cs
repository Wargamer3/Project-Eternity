using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a player asks this frame of the character it drives with keys, outside of a fight.
    public sealed class GroundMoveWish
    {
        // Where to, on the map, of unit length. Zero when it stays where it is.
        public Vector3 Direction;
        // Held down.
        public bool Crouches;
        public bool Runs;
        // Just pressed.
        public bool Rolls;
        public bool LiesDown;
        // It sits on the ground, or lies on its back once it does.
        public bool Rests;
        public bool TakesCover;
        // The rules of the moment leave it only this one, as in a match of the arena.
        public bool OnlyCrouches;
    }
}
