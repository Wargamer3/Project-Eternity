using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of Matataki's six fixed river ends (CEditArea::GetPartsExtra, CEditGround::CheckDelete and Clear): on a grid, the cell just off it
    /// that answers "river" where the scenery's channel meets the grid, and the cell inside next to it on which the town lays a river of its
    /// own at every load, which is never counted, deleted or picked up, nor taken by a water mill.
    /// </summary>
    public class GeoramaRiverEnd
    {
        public readonly int AreaIndex;
        public readonly Point Outside;
        public readonly Point Inside;

        public GeoramaRiverEnd(int AreaIndex, Point Outside, Point Inside)
        {
            this.AreaIndex = AreaIndex;
            this.Outside = Outside;
            this.Inside = Inside;
        }
    }
}
