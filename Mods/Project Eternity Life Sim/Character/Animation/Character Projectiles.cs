using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character shot or threw, until it stops showing.
    public sealed class CharacterProjectiles
    {
        // The hand closes on the weapon then, in the clip that catches it: Tools/Blender/create_ranged_strikes.py.
        private const float CatchSeconds = .42f;

        private readonly PlayerCharacter Shooter;
        private readonly List<ProjectileFlight> ListFlight;
        // The weapon on its way back that the hand already reaches for.
        private ProjectileFlight CaughtFlight;
        // The last gun it fired, null when its flash is over.
        private MuzzleBlast ActiveBlast;

        public CharacterProjectiles(PlayerCharacter Shooter)
        {
            this.Shooter = Shooter;
            ListFlight = new List<ProjectileFlight>();
        }

        // ReleaseSeconds: when the motion of the body lets the projectile go.
        public void Launch(Weapon StrikeWeapon, StrikeProjectile Projectile, PlayerCharacter Target, bool HitsTarget, float ReleaseSeconds)
        {
            float FlightSeconds = Projectile.GetFlightSeconds(CombatFrame.Distance(Shooter, Target));
            ListFlight.Add(new ProjectileFlight(StrikeWeapon, Projectile, Shooter, Target, HitsTarget, false, null, ReleaseSeconds, FlightSeconds));
        }

        // The gun fires when the motion of the body lets its shot go. What isn't a gun, or has no model of one, gives no fire.
        public void Fire(Weapon StrikeWeapon, float ReleaseSeconds)
        {
            if (StrikeWeapon.GetShownVisual() != null)
            {
                ActiveBlast = new MuzzleBlast(Shooter, StrikeWeapon, ReleaseSeconds);
            }
        }

        // A thrown weapon that comes back later leaves the hand, or the place where its last Strike left it, for the target. Returns the seconds until it reaches the target.
        // Distance: from where the weapon is to the target.
        public float LaunchReturningWeapon(Weapon ThrownWeapon, PlayerCharacter Target, float Distance, bool HitsTarget, float ReleaseSeconds)
        {
            ProjectileFlight PreviousFlight = GetWeaponFlight(ThrownWeapon);
            ListFlight.Remove(PreviousFlight);
            StrikeProjectile Projectile = StrikeProjectile.GetThrown(ThrownWeapon);
            float FlightSeconds = Projectile.GetFlightSeconds(Distance);
            ListFlight.Add(new ProjectileFlight(ThrownWeapon, Projectile, Shooter, Target, HitsTarget, true, PreviousFlight, ReleaseSeconds, FlightSeconds));
            return ReleaseSeconds + FlightSeconds;
        }

        // A thrown weapon leaves the hand for a point with no creature on it, in absolute space, and stays there until it lands or comes back. Returns the seconds until it gets
        // there. Distance: from the thrower to the point.
        public float LaunchWeaponAtPoint(Weapon ThrownWeapon, Vector3 AbsolutePoint, float Distance, float ReleaseSeconds)
        {
            ProjectileFlight PreviousFlight = GetWeaponFlight(ThrownWeapon);
            ListFlight.Remove(PreviousFlight);
            StrikeProjectile Projectile = StrikeProjectile.GetThrown(ThrownWeapon);
            float FlightSeconds = Projectile.GetFlightSeconds(Distance);
            ListFlight.Add(new ProjectileFlight(ThrownWeapon, Projectile, Shooter, AbsolutePoint, PreviousFlight, ReleaseSeconds, FlightSeconds));
            return ReleaseSeconds + FlightSeconds;
        }

        // The weapon leaves the place where its last Strike left it for the hand that threw it. Distance: from there to the thrower.
        public void ReturnWeapon(Weapon ThrownWeapon, float Distance)
        {
            ProjectileFlight PreviousFlight = GetWeaponFlight(ThrownWeapon);
            if (PreviousFlight != null)
            {
                ListFlight.Remove(PreviousFlight);
                float FlightSeconds = MathHelper.Max(CatchSeconds, PreviousFlight.Projectile.GetFlightSeconds(Distance));
                ListFlight.Add(new ProjectileFlight(ThrownWeapon, PreviousFlight.Projectile, Shooter, Shooter, true, true, PreviousFlight, 0f, FlightSeconds));
            }
        }

        // The weapon isn't in the air anymore, as when it fell to the ground on its way back.
        public void RemoveWeapon(Weapon ThrownWeapon)
        {
            ListFlight.Remove(GetWeaponFlight(ThrownWeapon));
        }

        // True while the weapon itself is out of the hand.
        public bool IsAway(Weapon HeldWeapon)
        {
            ProjectileFlight WeaponFlight = GetWeaponFlight(HeldWeapon);
            return WeaponFlight != null && WeaponFlight.HasLeftHand();
        }

        // True for a thrown weapon that left the hand for a target and waits there.
        public bool IsAtTarget(Weapon ThrownWeapon)
        {
            return GetWeaponFlight(ThrownWeapon) != null;
        }

        public void Advance(float Seconds)
        {
            if (ActiveBlast != null)
            {
                ActiveBlast.Advance(Seconds);
                if (ActiveBlast.HasEnded())
                {
                    ActiveBlast = null;
                }
            }

            for (int F = ListFlight.Count - 1; F >= 0; F--)
            {
                ProjectileFlight ActiveFlight = ListFlight[F];
                ActiveFlight.Advance(Seconds);
                if (ActiveFlight.IsReturning() && ActiveFlight != CaughtFlight && ActiveFlight.GetSecondsLeft() <= CatchSeconds)
                {
                    CaughtFlight = ActiveFlight;
                    Shooter.Animation.CatchWeapon(ActiveFlight.StrikeWeapon);
                }

                if (ActiveFlight.HasEnded())
                {
                    ListFlight.RemoveAt(F);
                }
            }
        }

        public void Draw(LifeSimRenderResources Resources, Matrix View, Matrix Projection, ModelLight Light)
        {
            if (ActiveBlast != null)
            {
                ActiveBlast.StartWhenFired(Resources);
            }

            foreach (ProjectileFlight ActiveFlight in ListFlight)
            {
                ActiveFlight.Draw(Resources, View, Projection, Light);
            }
        }

        // The flight of the weapon itself, null when what flies is only what it shot or nothing.
        private ProjectileFlight GetWeaponFlight(Weapon ThrownWeapon)
        {
            foreach (ProjectileFlight ActiveFlight in ListFlight)
            {
                if (ActiveFlight.StrikeWeapon == ThrownWeapon && (ActiveFlight.Projectile.IsWeapon || ActiveFlight.ComesBack))
                {
                    return ActiveFlight;
                }
            }

            return null;
        }
    }
}
