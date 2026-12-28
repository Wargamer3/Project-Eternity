using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body in a jump of an encounter: it crouches, stretches through the air for as long as the jump lasts, and lands.
    // The seconds are the ones the clips are authored with, in Tools/Blender/create_leap_and_flight.py.
    public sealed class LeapMotion
    {
        private enum Stages { Grounded, Crouching, Flying, Striking, Landing }

        // The feet leave the ground and come back to it then.
        public const float TakeoffSeconds = .28f;
        private const float LandingSeconds = .78f;
        // A weapon is raised by then in the clip of a leap that ends with its blow (Tools/Blender/create_reaching_strikes.py), which waits there for its target.
        public const float RaisedSeconds = .66f;
        private const string LeapClipPrefix = "Leap ";
        private const string StrikeClipPrefix = "Leaping Strike ";
        // A body that walks away this fast leaves its landing, once it has touched the ground for a moment.
        private const float WalkingSpeed = 1f * PracticeMath.UnitsPerMeter;
        private const float TouchdownSeconds = .1f;

        private readonly PlayerCharacter Character;
        private Stages Stage;
        private string Clip;
        private float FlightProgress;
        // The body raises its weapon in the air, for the blow at the end of the leap.
        public bool RaisesWeapon { get; private set; }

        public LeapMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // Starts reading the clip in the background.
        public void PrepareClips()
        {
            Character.Animation.BodyModel.PrepareAnimation(GetClip(LeapClipPrefix));
            Character.Animation.BodyModel.PrepareAnimation(GetClip(StrikeClipPrefix));
        }

        // The body is in the air, or touches the ground and hasn't risen from it yet.
        public bool IsLeaping()
        {
            return Stage == Stages.Flying || Stage == Stages.Striking || Stage == Stages.Landing;
        }

        // EndsWithStrike: the leap is made to Strike where it ends.
        public void Crouch(bool EndsWithStrike)
        {
            Stage = Stages.Crouching;
            StartClip(EndsWithStrike);
        }

        // A jump at the end of a run leaves the ground without a crouch.
        public void TakeOff(bool EndsWithStrike)
        {
            if (Stage != Stages.Crouching || !Character.Animation.IsPlayingCombatClip(Clip))
            {
                StartClip(EndsWithStrike);
            }

            Stage = Stages.Flying;
            FlightProgress = 0f;
        }

        // Progress: the share of the jump done, 0 at its takeoff and 1 at its landing.
        public void Fly(float Progress)
        {
            FlightProgress = Progress;
        }

        // The weapon the body raised comes down: its Strike plays the clip on.
        public void BringDownWeapon()
        {
            Stage = Stages.Striking;
        }

        public void Land()
        {
            if (Stage != Stages.Flying)
            {
                return;
            }

            Stage = Stages.Landing;
            if (RaisesWeapon && Character.Animation.IsPlayingCombatClip(Clip))
            {
                // Nobody to strike there: the body only lands.
                StartClip(false);
                Character.Animation.BodyModel.SetAnimationSeconds(LandingSeconds);
            }
        }

        // The jump ends before its landing, as one that is blocked or that ends in the air.
        public void End()
        {
            if (Stage != Stages.Grounded)
            {
                Stage = Stages.Grounded;
                Character.Animation.EndCombatMotion(Clip);
            }
        }

        // Keeps the clip in step with the jump, after the body advanced it.
        public void PoseClip()
        {
            if (Stage == Stages.Grounded)
            {
                return;
            }

            if (!Character.Animation.IsPlayingCombatClip(Clip))
            {
                if (Stage == Stages.Landing || Stage == Stages.Striking)
                {
                    Stage = Stages.Grounded;
                }

                return;
            }

            if (Stage == Stages.Flying)
            {
                float EndSeconds = LandingSeconds;
                if (RaisesWeapon)
                {
                    EndSeconds = RaisedSeconds;
                }

                Character.Animation.BodyModel.SetAnimationSeconds(MathHelper.Lerp(TakeoffSeconds, EndSeconds, FlightProgress));
            }
            else if (Stage == Stages.Landing && Character.Animation.GroundSpeed > WalkingSpeed
                && Character.Animation.BodyModel.AnimationSeconds > LandingSeconds + TouchdownSeconds)
            {
                End();
            }
        }

        private void StartClip(bool EndsWithStrike)
        {
            RaisesWeapon = EndsWithStrike && MeleeStrikeMotion.IsRaisedInLeap(Character.Combat.CurrentWeapon()) && GetClip(StrikeClipPrefix) != null;
            Clip = GetClip(LeapClipPrefix);
            if (RaisesWeapon)
            {
                Clip = GetClip(StrikeClipPrefix);
            }

            if (Clip != null)
            {
                Character.Animation.PlayCombatMotion(Clip);
            }
        }

        private string GetClip(string ClipPrefix)
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipPrefix + Character.Animation.GetHandsName());
        }
    }
}
