using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground a swing covers at its impact: a slice of circle in front of the swinging body, as wide as the weapon's arc,
    // reaching the weapon's reach past the edge of the body it hits, and as tall as a body.
    public static class ArenaSwingArc
    {
        public static bool Reaches(PlayerCharacter Attacker, ArenaWeapon SwingWeapon, PlayerCharacter Target)
        {
            return ReachesPoint(Attacker, SwingWeapon, ArenaGround.GetWorldPosition(Target), PhysicsManager.CharacterRadius);
        }

        // The same test for anything standing at the world point whose edge is TargetRadius from it, such as a deployable.
        public static bool ReachesPoint(PlayerCharacter Attacker, ArenaWeapon SwingWeapon, Vector3 TargetPosition, float TargetRadius)
        {
            if (!IsPointWithinReach(Attacker, SwingWeapon, TargetPosition, TargetRadius))
            {
                return false;
            }

            Vector3 Offset = TargetPosition - ArenaGround.GetWorldPosition(Attacker);
            float Distance = MathF.Sqrt(Offset.X * Offset.X + Offset.Y * Offset.Y);

            // A body pressed against the attacker is inside any arc.
            if (Distance <= PhysicsManager.CharacterRadius || SwingWeapon.ArcDegrees >= 360f)
            {
                return true;
            }

            float Yaw = ThirdPersonRig.YawOf(Attacker.RotationMatrix);
            float Facing = (MathF.Sin(Yaw) * Offset.X + MathF.Cos(Yaw) * Offset.Y) / Distance;
            return Facing >= MathF.Cos(MathHelper.ToRadians(SwingWeapon.ArcDegrees * 0.5f));
        }

        // Whether the weapon reaches the body from where the attacker stands, whichever way it faces.
        public static bool IsWithinReach(PlayerCharacter Attacker, ArenaWeapon SwingWeapon, PlayerCharacter Target)
        {
            return IsPointWithinReach(Attacker, SwingWeapon, ArenaGround.GetWorldPosition(Target), PhysicsManager.CharacterRadius);
        }

        public static bool IsPointWithinReach(PlayerCharacter Attacker, ArenaWeapon SwingWeapon, Vector3 TargetPosition, float TargetRadius)
        {
            Vector3 Offset = TargetPosition - ArenaGround.GetWorldPosition(Attacker);
            if (Math.Abs(Offset.Z) > PhysicsManager.CharacterLength)
            {
                return false;
            }

            float Distance = MathF.Sqrt(Offset.X * Offset.X + Offset.Y * Offset.Y);
            return Distance - TargetRadius <= SwingWeapon.GetReachUnits();
        }

        // Turns the attacker to face the body.
        public static void Face(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            Vector3 Offset = ArenaGround.GetWorldPosition(Target) - ArenaGround.GetWorldPosition(Attacker);
            if (Offset.X * Offset.X + Offset.Y * Offset.Y > 0.0001f)
            {
                Attacker.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Offset.X, Offset.Y));
            }
        }
    }
}
