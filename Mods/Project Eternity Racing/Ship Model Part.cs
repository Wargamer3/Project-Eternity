using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One shape of a procedural ship. Its matrix places the unit shape in the hull's frame, in simulation units from the hull's center:
    /// X forward, Y to the side and Z up.
    /// </summary>
    public class ShipModelPart
    {
        public enum Paints { Body, Trim, Canopy, Nacelle }

        public readonly ShapeMesh Shape;
        public readonly Matrix HullPlacement;
        public readonly Paints Paint;

        public ShipModelPart(ShapeMesh Shape, Matrix HullPlacement, Paints Paint)
        {
            this.Shape = Shape;
            this.HullPlacement = HullPlacement;
            this.Paint = Paint;
        }
    }
}
