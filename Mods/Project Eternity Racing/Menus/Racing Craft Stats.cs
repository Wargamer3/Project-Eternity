using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The six numbers the craft selection shows for a craft, as the original's vehicle profile computes them from its type's ship and its
    /// performance parts, each cut to a whole number: the top speed, the acceleration of the boosted thrust over the mass, the handling of the turning
    /// weight, the braking force over the mass, the mass and the hull's strength. The parts scale the ship as the race does, with no bot multiplier.
    /// </summary>
    public class RacingCraftStats
    {
        public readonly int TopSpeed;
        public readonly int Acceleration;
        public readonly int Handling;
        public readonly int Braking;
        public readonly int Mass;
        public readonly int Strength;

        public RacingCraftStats(RacingVehicle Vehicle, RacingCraft Craft)
        {
            WingPerformance Wings = Vehicle.GetWing(Craft.WingName);
            EnginePerformance Engine = Vehicle.GetEngine(Craft.EngineName);
            HullPerformance Hull = Vehicle.GetHull(Craft.HullName);
            BrakePerformance Brakes = Vehicle.GetBrake(Craft.BrakeName);
            ThrustConstants Thrust = Vehicle.Thrust;

            float ThrustMultiplier = 1f + (Wings.ThrustScale - 1f) * Thrust.ThrustUpgradeModifier;
            ThrustMultiplier *= 1f + (Engine.ThrustMultiplier - 1f) * Thrust.ThrustUpgradeModifier;
            ThrustMultiplier /= 1f + (Hull.MassScale - 1f) * ShipSimulation.HullMassThrustLoss;
            float BrakeMultiplier = 1f + (Brakes.BrakeScale - 1f) * Thrust.BrakeUpgradeModifier;
            float ForwardDragCoefficient = Vehicle.AirDrag.ForwardDragCoefficient * Wings.AirResistanceScale;

            float ShipMass = Vehicle.Physics.Mass * Hull.MassScale;
            float MaxSpeed = MathF.Sqrt(2f * ThrustMultiplier * Thrust.ThrustForce / ForwardDragCoefficient);
            float BoostedThrust = Thrust.ThrustForce * ThrustMultiplier * Thrust.MaxBoostFactor * Thrust.MaxBoostFactor;

            TopSpeed = (int)((MaxSpeed - 8000f) / 170f);
            Acceleration = (int)((BoostedThrust / ShipMass - 2000f) / 400f);
            Handling = (int)((MathF.Sqrt(Vehicle.Centripetal.TurningWeight * Wings.ManeuverabilityScale) * 20f - 10f) * 3.33333f);
            Braking = (int)((Thrust.BrakingForce * BrakeMultiplier / ShipMass - 1000f) / 85f);
            Mass = (int)(ShipMass / 3.6f);
            Strength = (int)((Vehicle.Damage.Strength * Hull.Strength - 2f) / 0.13f);
        }
    }
}
