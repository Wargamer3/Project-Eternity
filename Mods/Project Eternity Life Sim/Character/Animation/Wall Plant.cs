using System.Numerics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How an arm holds on to a wall, in the space of the body.
    public sealed class WallPlant
    {
        // From how the hand is turned now to how it is on the wall.
        public readonly Quaternion Swing;
        public readonly Vector3 Wrist;
        // The way the elbow points from the line of the arm.
        public readonly Vector3 ElbowGuide;

        public WallPlant(Quaternion Swing, Vector3 Wrist, Vector3 ElbowGuide)
        {
            this.Swing = Swing;
            this.Wrist = Wrist;
            this.ElbowGuide = ElbowGuide;
        }
    }
}
