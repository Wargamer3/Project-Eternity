using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the body of a fighter moves on its own in an action fight: a dodge, the step into a blow, and turning to its foe.
    public static class ActionStep
    {
        // How fast a fighter sets off and stops, in meters per second each second.
        private const float LegAcceleration = 28f;

        // The body goes at this speed at once, in the direction in its chunk, and follows the ground, unlike the dash of the arena (DashMotion), which keeps its height.
        public static void Dash(PlayerCharacter Combatant, Vector3 Direction, float SpeedMeters, double Seconds)
        {
            float SpeedUnits = SpeedMeters * PracticeMath.UnitsPerMeter;
            PhysicsManager Physics = Combatant.Movement.Physics;
            if (Physics != null && Physics.Drives(Combatant))
            {
                Physics.Steer(Combatant, Direction, SpeedUnits);
                Physics.HastenSteps(Combatant, float.MaxValue, 1f);
                return;
            }

            Combatant.Movement.StepBody(Direction * SpeedUnits * Convert.ToSingle(Seconds));
        }

        // The body a player moves reaches the speed its legs ask for as fast as a fighter does.
        public static void HastenLegs(PlayerCharacter Combatant, double Seconds)
        {
            PhysicsManager Physics = Combatant.Movement.Physics;
            if (Physics != null && Physics.Drives(Combatant))
            {
                Physics.HastenSteps(Combatant, LegAcceleration * PracticeMath.UnitsPerMeter, Convert.ToSingle(Seconds));
            }
        }

        public static void Turn(PlayerCharacter Combatant, float Yaw, float RadiansPerSecond, double Seconds)
        {
            float CurrentYaw = ThirdPersonRig.YawOf(Combatant.RotationMatrix);
            float LargestTurn = RadiansPerSecond * Convert.ToSingle(Seconds);
            float Turned = MathHelper.Clamp(MathHelper.WrapAngle(Yaw - CurrentYaw), -LargestTurn, LargestTurn);
            Combatant.RotationMatrix = Matrix.CreateRotationY(CurrentYaw + Turned);
        }
    }
}
