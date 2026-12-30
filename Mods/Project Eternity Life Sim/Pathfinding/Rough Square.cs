using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One square of the outline of a long walk, and what the search knows of it.
    /// </summary>
    public sealed class RoughSquare
    {
        public readonly int X;
        public readonly int Y;
        // On the ground, in the space of the world.
        public readonly Vector3 Middle;
        public readonly bool IsOpen;
        // What a step costs there, against 1 for a step on open ground.
        public readonly float StepCost;
        // From the start of the walk.
        public float Cost;
        // Null for the first square.
        public RoughSquare Previous;
        public bool IsDone;

        public RoughSquare(int X, int Y, Vector3 Middle, bool IsOpen, float StepCost)
        {
            this.X = X;
            this.Y = Y;
            this.Middle = Middle;
            this.IsOpen = IsOpen;
            this.StepCost = StepCost;
            Cost = float.MaxValue;
        }
    }
}
