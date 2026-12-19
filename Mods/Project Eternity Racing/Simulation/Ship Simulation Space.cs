using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The ship rules work in simulation space: X is the nose, Z is the world's up and Y = Z x X, with 50 units per world unit.
    /// The world's up is -Y and a ship with no rotation faces -Z, so simulation Y is the world's +X.
    /// The chase camera shows the world's +X on the left, so a positive turn in simulation space turns left on screen.
    /// </summary>
    public static class ShipSimulationSpace
    {
        public const float UnitsPerWorldUnit = 50f;

        /// <summary>
        /// Rotates a world direction, angular velocity or torque onto the simulation axes.
        /// </summary>
        public static Vector3 ToSimulationAxes(Vector3 WorldVector)
        {
            return new Vector3(-WorldVector.Z, WorldVector.X, -WorldVector.Y);
        }

        /// <summary>
        /// Rotates a simulation direction, angular velocity or torque onto the world axes.
        /// </summary>
        public static Vector3 ToWorldAxes(Vector3 SimulationVector)
        {
            return new Vector3(SimulationVector.Y, -SimulationVector.Z, -SimulationVector.X);
        }

        /// <summary>
        /// Rotates and scales a world position, velocity or force into simulation units.
        /// </summary>
        public static Vector3 ToSimulationUnits(Vector3 WorldVector)
        {
            return ToSimulationAxes(WorldVector) * UnitsPerWorldUnit;
        }

        /// <summary>
        /// Rotates and scales a simulation position, velocity or force into world units.
        /// </summary>
        public static Vector3 ToWorldUnits(Vector3 SimulationVector)
        {
            return ToWorldAxes(SimulationVector) / UnitsPerWorldUnit;
        }
    }
}
