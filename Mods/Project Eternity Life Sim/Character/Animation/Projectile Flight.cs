using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a ranged Strike sends, from the moment the motion of the body lets it go: it flies to the target's chest, where it stays a moment on a hit, or past the target
    /// on a miss. A weapon that comes back to its thrower stays where it struck until it leaves for another target or for the hand. Its ends are found where the bodies are
    /// drawn, so it follows the target that it struck.
    /// </summary>
    public sealed class ProjectileFlight
    {
        // The share of the projectile behind its head when it stands in the target.
        private const float StuckDepth = .15f;
        private const float StuckSeconds = 1.5f;
        // The arm of a launcher on the back lets its stone go over the head.
        private const float OverHead = .3f * PracticeMath.UnitsPerMeter;
        // A missed shot flies this many times the distance to the target, aside from it.
        private const float MissReach = 1.8f;
        private const float MissAside = .5f * PracticeMath.UnitsPerMeter;
        // A weapon that will come back falls to the ground this far behind the target it missed.
        private const float MissedWeaponReach = 1.5f * PracticeMath.UnitsPerMeter;

        private static readonly List<string> ListWeaponHand = new List<string> { "RightHand" };

        public readonly Weapon StrikeWeapon;
        public readonly StrikeProjectile Projectile;
        private readonly PlayerCharacter Shooter;
        // The shooter itself for a weapon that comes back to its hand. Null for a weapon thrown at a point with no creature on it.
        private readonly PlayerCharacter Target;
        private readonly bool HitsTarget;
        public readonly bool ComesBack;
        // Where the weapon was before this flight. Null when it leaves the hand.
        private readonly ProjectileFlight PreviousFlight;
        private readonly float ReleaseSeconds;
        private readonly float FlightSeconds;
        private float ElapsedSeconds;
        // The ends of the flight in absolute space, set where it is first drawn after its release; a point it is thrown at is known before. The last place is where it was drawn
        // last.
        private bool IsReleased;
        private Vector3 StartAbsolute;
        private Vector3 MissEndAbsolute;
        private Vector3 LastAbsolute;

        public ProjectileFlight(Weapon StrikeWeapon, StrikeProjectile Projectile, PlayerCharacter Shooter, PlayerCharacter Target, bool HitsTarget, bool ComesBack,
            ProjectileFlight PreviousFlight, float ReleaseSeconds, float FlightSeconds)
        {
            this.StrikeWeapon = StrikeWeapon;
            this.Projectile = Projectile;
            this.Shooter = Shooter;
            this.Target = Target;
            this.HitsTarget = HitsTarget;
            this.ComesBack = ComesBack;
            this.PreviousFlight = PreviousFlight;
            this.ReleaseSeconds = ReleaseSeconds;
            this.FlightSeconds = FlightSeconds;
        }

        // A weapon thrown at a point with no creature on it, in absolute space, where it stays until it lands or comes back.
        public ProjectileFlight(Weapon StrikeWeapon, StrikeProjectile Projectile, PlayerCharacter Shooter, Vector3 AbsolutePoint, ProjectileFlight PreviousFlight,
            float ReleaseSeconds, float FlightSeconds)
            : this(StrikeWeapon, Projectile, Shooter, null, false, true, PreviousFlight, ReleaseSeconds, FlightSeconds)
        {
            MissEndAbsolute = AbsolutePoint;
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
        }

        public bool HasLeftHand()
        {
            return PreviousFlight != null || ElapsedSeconds >= ReleaseSeconds;
        }

        // True for a weapon on its way back to the hand that threw it.
        public bool IsReturning()
        {
            return Target == Shooter;
        }

        public float GetSecondsLeft()
        {
            return ReleaseSeconds + FlightSeconds - ElapsedSeconds;
        }

        public bool HasEnded()
        {
            if (IsReturning())
            {
                return GetSecondsLeft() <= 0f;
            }

            if (ComesBack)
            {
                return false;
            }

            if (!HitsTarget)
            {
                return ElapsedSeconds >= ReleaseSeconds + FlightSeconds * MissReach;
            }

            if (Projectile.StaysInTarget)
            {
                return ElapsedSeconds >= ReleaseSeconds + FlightSeconds + StuckSeconds;
            }

            return GetSecondsLeft() <= 0f;
        }

        // Draws the projectile once it has left the hand, in the render frame of the bodies being drawn.
        public void Draw(LifeSimRenderResources Resources, Matrix View, Matrix Projection, ModelLight Light)
        {
            if (ElapsedSeconds < ReleaseSeconds || HasEnded())
            {
                return;
            }

            float Length = Projectile.GetWorldLength(Resources, Shooter.Animation.BodyScale);
            if (!IsReleased)
            {
                Release(Length);
            }

            Vector3 From = WorldAnchor.Render(StartAbsolute);
            Vector3 To = GetEnd();
            float Share = 1f;
            float Duration = GetFlightDuration();
            if (Duration > 0f)
            {
                Share = Math.Min(1f, (ElapsedSeconds - ReleaseSeconds) / Duration);
            }

            float Rise = Vector3.Distance(From, To) * Projectile.ArcRise;
            Vector3 Head = Vector3.Lerp(From, To, Share) + Vector3.Up * (4f * Rise * Share * (1f - Share));
            Vector3 Heading = To - From + Vector3.Up * (4f * Rise * (1f - 2f * Share));
            if (Heading.LengthSquared() < .0001f)
            {
                return;
            }

            Heading.Normalize();
            Vector3 Side = Vector3.Up;
            if (Math.Abs(Vector3.Dot(Heading, Vector3.Up)) > .99f)
            {
                Side = Vector3.Forward;
            }

            float BackShare = .5f;
            if (Share >= 1f && !IsReturning())
            {
                BackShare = .5f - StuckDepth;
            }

            // It makes whole turns, so it arrives point first.
            float Turns = MathF.Round(Projectile.GetTurnsPerSecond(Resources) * Duration);
            Vector3 Center = Head - Heading * (Length * BackShare);
            Matrix World = Projectile.GetModelMatrix(Resources, Shooter.Animation.BodyScale) * Projectile.GetSpin(Resources, Turns * Share) * Matrix.CreateWorld(Center, Heading, Side);
            Projectile.Visual.DrawAt(Resources, View, Projection, World, Light);
            LastAbsolute = WorldAnchor.Absolute(Head);
        }

        private void Release(float Length)
        {
            IsReleased = true;
            Vector3 Start = GetStart();
            StartAbsolute = WorldAnchor.Absolute(Start);
            LastAbsolute = StartAbsolute;
            if (Target == null)
            {
                return;
            }

            Vector3 Ahead = GetChest(Target) - Start;
            Vector3 Across = Vector3.Cross(Ahead, Vector3.Up);
            if (Across.LengthSquared() > .0001f)
            {
                Across.Normalize();
            }

            Vector3 MissEnd = Start + Ahead * MissReach + Across * MissAside;
            if (ComesBack)
            {
                // Its point is in the ground, behind the feet of the target.
                Vector3 Flat = new Vector3(Ahead.X, 0f, Ahead.Z);
                if (Flat.LengthSquared() > .0001f)
                {
                    Flat.Normalize();
                }

                MissEnd = Target.WorldMatrix.Translation + Flat * MissedWeaponReach + Across * MissAside + Vector3.Up * (Length * .05f);
            }

            MissEndAbsolute = WorldAnchor.Absolute(MissEnd);
        }

        // A shot that misses goes on as fast as it flew to the target.
        private float GetFlightDuration()
        {
            if (HitsTarget || ComesBack)
            {
                return FlightSeconds;
            }

            return FlightSeconds * MissReach;
        }

        private Vector3 GetStart()
        {
            if (PreviousFlight != null)
            {
                return WorldAnchor.Render(PreviousFlight.LastAbsolute);
            }

            if (StrikeWeapon.HangsFromHand() && Shooter.Animation.GetHangingWeapon(StrikeWeapon).IsShowing(Shooter.Animation.GetHeldVisual(StrikeWeapon)))
            {
                return Shooter.Animation.GetHangingWeapon(StrikeWeapon).GetWeight();
            }

            if (StrikeWeapon.GetShownVisual() != null && StrikeWeapon.GetShownVisual().IsOnBack())
            {
                return Shooter.Animation.GetBonePosition("Head") + Vector3.Up * OverHead;
            }

            if (!Projectile.IsWeapon && StrikeWeapon.GetShownVisual() != null)
            {
                return Shooter.Movement.TraversalEquipment.AttachmentWorld(Shooter, Shooter.Animation.GetHeldVisual(StrikeWeapon), Shooter.WorldMatrix).Translation;
            }

            return GetHand();
        }

        private Vector3 GetEnd()
        {
            if (IsReturning())
            {
                return GetHand();
            }

            if (HitsTarget)
            {
                return GetChest(Target);
            }

            return WorldAnchor.Render(MissEndAbsolute);
        }

        // The hand of the shooter that has the weapon.
        private Vector3 GetHand()
        {
            if (Shooter.Animation.SecondWeapon.IsHolding(StrikeWeapon))
            {
                return Shooter.Animation.GetBonePosition("LeftHand");
            }

            return Shooter.Animation.GetBonePosition(Shooter.Animation.GetHandNames(ListWeaponHand)[0]);
        }

        private static Vector3 GetChest(PlayerCharacter Body)
        {
            return Body.Animation.GetBonePosition("Spine2");
        }
    }
}
