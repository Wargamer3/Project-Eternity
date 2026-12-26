using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a spell that takes its user somewhere lands in an action fight: the farthest free place on the ground the way its player points.
    public static class ActionTeleportAim
    {
        private const float FarthestMeters = 12f;
        private const float NearestMeters = 2f;
        private const float StepMeters = 1f;

        // Sets the destination of the activation (EffectActivationContext). False when there is no room that way.
        public static bool Point(OverworldEncounter Encounter, PlayerCharacter User, float AimYaw)
        {
            MapInfo Frame = CombatFrame.FrameOf(User);
            Vector3 Direction = new Vector3(MathF.Sin(AimYaw), MathF.Cos(AimYaw), 0f);
            for (float Meters = FarthestMeters; Meters >= NearestMeters; Meters -= StepMeters)
            {
                Vector3 Place = User.Position + Direction * (Meters * PracticeMath.UnitsPerMeter);
                Place.Z = CombatFrame.GetStandingHeight(Frame, Place);
                if (Encounter.Fight.Spells.CanTeleportTo(User, User, Place, Convert.ToInt32(MathF.Ceiling(Meters / PracticeMath.FeetToMeters)) + 1))
                {
                    User.SharedMapContex.ActivationContext.HasDestination = true;
                    User.SharedMapContex.ActivationContext.Destination = Place;
                    return true;
                }
            }

            return false;
        }

        public static void Forget(PlayerCharacter User)
        {
            User.SharedMapContex.ActivationContext.HasDestination = false;
        }
    }
}
