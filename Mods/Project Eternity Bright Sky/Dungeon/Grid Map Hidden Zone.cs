using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A place of a map from where some of its parts are never seen (DRAW_OFF_RECT, CMap::CreateDrawRect).
    /// </summary>
    public class GridMapHiddenZone
    {
        /// <summary>
        /// Where the party stands.
        /// </summary>
        private readonly BoundingBox Area;

        /// <summary>
        /// Where the parts that are not drawn stand.
        /// </summary>
        private readonly BoundingBox HiddenArea;

        public GridMapHiddenZone(BoundingBox Area, BoundingBox HiddenArea)
        {
            this.Area = Area;
            this.HiddenArea = HiddenArea;
        }

        public bool IsIn(Vector3 Position)
        {
            return Area.Contains(Position) != ContainmentType.Disjoint;
        }

        public bool IsHidden(Vector3 PartCenter)
        {
            return HiddenArea.Contains(PartCenter) != ContainmentType.Disjoint;
        }
    }
}
