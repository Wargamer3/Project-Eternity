using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// The track objects keep their places in simulation space, which the editor's viewport shows in world space.
    /// </summary>
    public static class TrackEditorSpace
    {
        public static Vector3 ToWorldUnits(System.Numerics.Vector3 SimulationVector)
        {
            System.Numerics.Vector3 WorldVector = ShipSimulationSpace.ToWorldUnits(SimulationVector);

            return new Vector3(WorldVector.X, WorldVector.Y, WorldVector.Z);
        }

        public static Vector3 ToWorldAxes(System.Numerics.Vector3 SimulationVector)
        {
            System.Numerics.Vector3 WorldVector = ShipSimulationSpace.ToWorldAxes(SimulationVector);

            return new Vector3(WorldVector.X, WorldVector.Y, WorldVector.Z);
        }

        public static System.Numerics.Vector3 ToSimulationUnits(Vector3 WorldVector)
        {
            return ShipSimulationSpace.ToSimulationUnits(new System.Numerics.Vector3(WorldVector.X, WorldVector.Y, WorldVector.Z));
        }

        public static System.Numerics.Vector3 ToSimulationAxes(Vector3 WorldVector)
        {
            return ShipSimulationSpace.ToSimulationAxes(new System.Numerics.Vector3(WorldVector.X, WorldVector.Y, WorldVector.Z));
        }
    }
}
