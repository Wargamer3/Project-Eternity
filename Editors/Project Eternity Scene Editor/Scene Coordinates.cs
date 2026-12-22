using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Writes the coordinates the mouse gives as a scene key holds them.
    /// </summary>
    public static class SceneCoordinates
    {
        public static string Write(Vector3 Coordinates)
        {
            return FormattableString.Invariant($"{RoundCoordinate(Coordinates.X)}, {RoundCoordinate(Coordinates.Y)}, {RoundCoordinate(Coordinates.Z)}");
        }

        private static double RoundCoordinate(float Coordinate)
        {
            // Adding zero turns -0 into 0.
            return Math.Round(Coordinate, 3) + 0.0;
        }
    }
}
