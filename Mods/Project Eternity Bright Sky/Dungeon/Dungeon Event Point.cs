using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An event point of a town map (EdInitEventPoint's EPARTS_FUNC_EVENT, kind 18, with a program above 0): while the player stands within
    /// Range of it (EdGetEvent: the distance to the point, below trigger_range[0]), its program runs each walk tick, and checks the pad itself
    /// (a "!" until OK), as Dark Heaven Castle's way into the Gallery of Time and the Moon Sea's cannon do.
    /// </summary>
    public class DungeonEventPoint
    {
        public readonly Vector3 Position;
        public readonly float Range;
        public readonly int Program;

        public DungeonEventPoint(Vector3 Position, float Range, int Program)
        {
            this.Position = Position;
            this.Range = Range;
            this.Program = Program;
        }

        /// <summary>
        /// The event points of a scene part's functions, placed with the part.
        /// </summary>
        public static void AddEventPoints(List<DungeonEventPoint> ListEventPoint, List<DungeonSceneFunction> ListFunction, string PartName, Matrix World)
        {
            foreach (DungeonSceneFunction ActiveFunction in ListFunction)
            {
                if (ActiveFunction.Kind != DungeonSceneFunction.EventKind || ActiveFunction.PartName != PartName || (int)ActiveFunction.Values.X <= 0)
                {
                    continue;
                }

                ListEventPoint.Add(new DungeonEventPoint(Vector3.Transform(ActiveFunction.Position, World), ActiveFunction.Parameters.X,
                    (int)ActiveFunction.Values.X));
            }
        }

        /// <summary>
        /// EdGetEvent: the nearest point the place is within the range of, or null.
        /// </summary>
        public static DungeonEventPoint Find(List<DungeonEventPoint> ListEventPoint, Vector3 Place)
        {
            DungeonEventPoint NearestPoint = null;
            float NearestDistance = float.MaxValue;
            foreach (DungeonEventPoint ActivePoint in ListEventPoint)
            {
                float Distance = Vector3.Distance(ActivePoint.Position, Place);
                if (Distance < ActivePoint.Range && Distance < NearestDistance)
                {
                    NearestPoint = ActivePoint;
                    NearestDistance = Distance;
                }
            }

            return NearestPoint;
        }
    }
}
