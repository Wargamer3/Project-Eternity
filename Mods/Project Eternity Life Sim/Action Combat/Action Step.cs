using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the body of a fighter moves on its own in an action fight: a dodge, the step into a blow, and turning to its foe.
    public static class ActionStep
    {
        // How fast a fighter sets off and stops, in meters per second each second.
        private const float LegAcceleration = 28f;
        // A large body never turns faster than this, in radians per second, and ends its turn that fast, each second, for what is left of it.
        private const float LargeBodyTurnRate = 4.5f;
        private const float TurnEndRate = 7f;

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

            Combatant.Movement.StepOverLand(Direction * SpeedUnits * Convert.ToSingle(Seconds));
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
            float WantedTurn = MathHelper.WrapAngle(Yaw - CurrentYaw);
            float QuicknessShare = GetQuicknessShare(Combatant);
            float LargestTurn = RadiansPerSecond * QuicknessShare * Convert.ToSingle(Seconds);
            if (QuicknessShare < 1f)
            {
                LargestTurn = Math.Min(LargestTurn, Math.Min(LargeBodyTurnRate, Math.Abs(WantedTurn) * TurnEndRate) * Convert.ToSingle(Seconds));
            }

            Combatant.RotationMatrix = Matrix.CreateRotationY(CurrentYaw + MathHelper.Clamp(WantedTurn, -LargestTurn, LargestTurn));
        }

        // 1 for a body no larger than a person. A larger one is slower to turn and to set off.
        public static float GetQuicknessShare(PlayerCharacter Combatant)
        {
            return Math.Min(1f, PracticeMath.ToUnits(2.5f) / Combatant.CreatureSize.GetSpaceRadiusUnits());
        }
    }
}
