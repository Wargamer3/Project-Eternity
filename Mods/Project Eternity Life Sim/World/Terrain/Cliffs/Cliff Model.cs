using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A cliff model written to the disk, and where it stands in the world.
    internal sealed class CliffModel
    {
        internal readonly string ModelPath;
        internal readonly Vector3 Origin;
        // Its bounds around the origin, in metres.
        internal readonly BoundingBox Bounds;
        // The grass that runs to the edge of its walls, by the chunk whose ground draws it.
        internal readonly Dictionary<Point, List<GroundStrip>> DicGrassByCell;

        internal CliffModel(string ModelPath, Vector3 Origin, BoundingBox Bounds, Dictionary<Point, List<GroundStrip>> DicGrassByCell)
        {
            this.ModelPath = ModelPath;
            this.Origin = Origin;
            this.Bounds = Bounds;
            this.DicGrassByCell = DicGrassByCell;
        }
    }
}
