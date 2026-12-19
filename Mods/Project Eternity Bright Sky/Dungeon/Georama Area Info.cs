using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An EDITAREA line of a town's mapinfo.cfg (CommandEDITAREA): the grid model drawn while building, the cells across and down, a cell's
    /// width and a height unit, and the grid's north-west corner. Muska Racka's is 14 by 14 cells of 100 from -700, 0, -700.
    /// </summary>
    public class GeoramaAreaInfo
    {
        public readonly string GridModelName;
        public readonly int Columns;
        public readonly int Rows;
        public readonly float UnitSize;
        public readonly float UnitAltitude;
        public readonly Vector3 Origin;

        public GeoramaAreaInfo(string GridModelName, int Columns, int Rows, float UnitSize, float UnitAltitude, Vector3 Origin)
        {
            this.GridModelName = GridModelName;
            this.Columns = Columns;
            this.Rows = Rows;
            this.UnitSize = UnitSize;
            this.UnitAltitude = UnitAltitude;
            this.Origin = Origin;
        }
    }
}
