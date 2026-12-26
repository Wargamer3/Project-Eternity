using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What an attack covers when it lands: a slice of circle in front of the attacker, as far as the attack reaches the target.
    public static class ActionArc
    {
        public static bool Reaches(PlayerCharacter Attacker, PlayerCharacter Target, Weapon AttackWeapon, float ArcDegrees)
        {
            return IsWithinReach(Attacker, Target, AttackWeapon) && IsInFront(Attacker, Target, ArcDegrees);
        }

        public static bool IsWithinReach(PlayerCharacter Attacker, PlayerCharacter Target, Weapon AttackWeapon)
        {
            Vector3 Offset = GetOffset(Attacker, Target);
            return Math.Abs(Offset.Z) <= PhysicsManager.CharacterLength && GetDistance(Attacker, Target) <= OverworldEncounter.GetMeleeReachUnits(Attacker, Target, AttackWeapon);
        }

        // A creature pressed against the body is in front of it, whichever way it faces.
        public static bool IsInFront(PlayerCharacter Character, PlayerCharacter Other, float ArcDegrees)
        {
            Vector3 Offset = GetOffset(Character, Other);
            float Distance = MathF.Sqrt(Offset.X * Offset.X + Offset.Y * Offset.Y);
            if (Distance <= PhysicsManager.CharacterRadius)
            {
                return true;
            }

            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            float Facing = (MathF.Sin(Yaw) * Offset.X + MathF.Cos(Yaw) * Offset.Y) / Distance;
            return Facing >= MathF.Cos(MathHelper.ToRadians(ArcDegrees * .5f));
        }

        public static float GetDistance(PlayerCharacter Character, PlayerCharacter Other)
        {
            Vector3 Offset = GetOffset(Character, Other);
            return MathF.Sqrt(Offset.X * Offset.X + Offset.Y * Offset.Y);
        }

        public static float GetYawTo(PlayerCharacter Character, PlayerCharacter Other)
        {
            Vector3 Offset = GetOffset(Character, Other);
            return MathF.Atan2(Offset.X, Offset.Y);
        }

        // From the character to the other, in the frame of the character's chunk.
        private static Vector3 GetOffset(PlayerCharacter Character, PlayerCharacter Other)
        {
            return CombatFrame.PositionSeenBy(Character, Other) - Character.Position;
        }
    }
}
