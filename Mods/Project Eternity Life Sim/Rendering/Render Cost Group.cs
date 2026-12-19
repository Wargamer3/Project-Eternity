using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What one building, prop batch or foliage set cost to draw in a frame, and which representation drew it.
    public sealed class RenderCostGroup
    {
        public readonly string Label;
        public readonly RenderCostFrame.Categories Category;
        // How the group drew, such as "Pieces", "Proxy", "Horizon mass" or "Trees (GPU culled)".
        public readonly string Representation;
        // What the representation drew in more detail, such as how many pieces drew at each authored LOD, or empty.
        public string Detail = string.Empty;
        // The building the group belongs to, or null for foliage and loose props.
        public readonly Structure House;
        // World X and Y on the ground, absolute height.
        public readonly Vector3 WorldPoint;
        public long Draws;
        public long Triangles;
        // How many instances the group holds, such as trees in a set, or 0 when it does not apply.
        public int Instances;
        // The draws went through indirect calls whose triangles the GPU decides, so Triangles is a lower bound.
        public bool HasUncountedTriangles;

        public RenderCostGroup(string Label, RenderCostFrame.Categories Category, string Representation, Structure House, Vector3 WorldPoint)
        {
            this.Label = Label;
            this.Category = Category;
            this.Representation = Representation;
            this.House = House;
            this.WorldPoint = WorldPoint;
        }
    }
}
