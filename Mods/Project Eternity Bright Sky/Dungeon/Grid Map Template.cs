using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A PARTS template of a Dark Cloud 2 map file: the pieces one floor cell places, by the name the parts table gives it, its event boxes, its
    /// sound sources, its healing springs (the "pos" points named kaifuku), its other named places and what Max's camera takes ideas from.
    /// </summary>
    public class GridMapTemplate
    {
        /// <summary>
        /// The walls of MOVE_FLAG, the sides the mini map's sight does not pass (AUTOMAP_WALL_*).
        /// </summary>
        public const int WallNegativeX = 0x1;
        public const int WallNegativeZ = 0x2;
        public const int WallPositiveX = 0x4;
        public const int WallPositiveZ = 0x8;

        public readonly string Name;
        public readonly List<GridMapPiece> ListPiece;
        public readonly List<GridMapEvent> ListEvent;
        public readonly List<GridMapSound> ListSound;
        public readonly List<Vector3> ListHealingPoint;
        public readonly List<GridMapPoint> ListPoint;
        public readonly List<GridMapSubject> ListSubject;
        public readonly List<GridMapPointLight> ListPointLight;
        public readonly List<GridMapFire> ListFire;

        /// <summary>
        /// LIGHT_FLAG: whether the map's lights reach the part, or only its ambient, and whether the map's lamps do.
        /// </summary>
        public bool IsLit;
        public bool IsLitByLamps;
        public int MoveFlag;

        public GridMapTemplate(string Name)
        {
            this.Name = Name;
            ListPiece = new List<GridMapPiece>();
            ListEvent = new List<GridMapEvent>();
            ListSound = new List<GridMapSound>();
            ListHealingPoint = new List<Vector3>();
            ListPoint = new List<GridMapPoint>();
            ListSubject = new List<GridMapSubject>();
            ListPointLight = new List<GridMapPointLight>();
            ListFire = new List<GridMapFire>();
            IsLit = true;
            IsLitByLamps = true;
            MoveFlag = 0;
        }

        /// <summary>
        /// The part's place of that name, or null.
        /// </summary>
        public GridMapPoint GetPoint(string PointName)
        {
            foreach (GridMapPoint ActivePoint in ListPoint)
            {
                if (ActivePoint.Name == PointName)
                {
                    return ActivePoint;
                }
            }

            return null;
        }
    }
}
