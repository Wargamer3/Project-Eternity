using System;
using Microsoft.Xna.Framework;
using SimulationVector3 = System.Numerics.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A box that detects the ships without blocking them, in world units: its center, its orientation and its half size on its own axes.
    /// WorldMatrix takes the box from -1 to 1 on every axis to the world. It is built from a box in simulation space, whose axes may be mirrored,
    /// as the scenery's are once on the simulation axes; a mirrored box is the same box with its Z axis turned around.
    /// </summary>
    public class TriggerBox
    {
        public readonly Vector3 Center;
        public readonly Quaternion Orientation;
        public readonly Vector3 HalfSize;
        public readonly Matrix WorldMatrix;
        private readonly Matrix WorldToBox;

        public TriggerBox(SimulationVector3 SimulationCenter, SimulationVector3 AxisX, SimulationVector3 AxisY, SimulationVector3 AxisZ, SimulationVector3 SimulationHalfSize)
        {
            if (SimulationVector3.Dot(SimulationVector3.Cross(AxisX, AxisY), AxisZ) < 0f)
            {
                AxisZ = -AxisZ;
            }

            Matrix Rotation = Matrix.Identity;
            Rotation.Right = ToXna(ShipSimulationSpace.ToWorldAxes(AxisX));
            Rotation.Up = ToXna(ShipSimulationSpace.ToWorldAxes(AxisY));
            Rotation.Backward = ToXna(ShipSimulationSpace.ToWorldAxes(AxisZ));

            Center = ToXna(ShipSimulationSpace.ToWorldUnits(SimulationCenter));
            Orientation = Quaternion.CreateFromRotationMatrix(Rotation);
            HalfSize = ToXna(SimulationHalfSize / ShipSimulationSpace.UnitsPerWorldUnit);
            WorldMatrix = Matrix.CreateScale(HalfSize) * Rotation * Matrix.CreateTranslation(Center);
            WorldToBox = Matrix.Invert(WorldMatrix);
        }

        /// <summary>
        /// Whether the place, in world units, is inside the box.
        /// </summary>
        public bool IsInside(Vector3 WorldPosition)
        {
            Vector3 BoxPosition = Vector3.Transform(WorldPosition, WorldToBox);

            return Math.Abs(BoxPosition.X) <= 1f && Math.Abs(BoxPosition.Y) <= 1f && Math.Abs(BoxPosition.Z) <= 1f;
        }

        private static Vector3 ToXna(SimulationVector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }
    }
}
