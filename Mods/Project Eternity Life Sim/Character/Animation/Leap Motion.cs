using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body in a jump of an encounter: it crouches, stretches through the air for as long as the jump lasts, and lands.
    // The seconds are the ones the clips are authored with, in Tools/Blender/create_leap_and_flight.py.
    public sealed class LeapMotion
    {
        private enum Stages { Grounded, Crouching, Flying, Landing }

        // The feet leave the ground and come back to it then.
        public const float TakeoffSeconds = .28f;
        private const float LandingSeconds = .78f;
        // A body that walks away this fast leaves its landing, once it has touched the ground for a moment.
        private const float WalkingSpeed = 1f * PracticeMath.UnitsPerMeter;
        private const float TouchdownSeconds = .1f;

        private readonly PlayerCharacter Character;
        private Stages Stage;
        private string Clip;
        private float FlightProgress;

        public LeapMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // Starts reading the clip in the background.
        public void PrepareClips()
        {
            Character.Animation.BodyModel.PrepareAnimation(GetClip());
        }

        // The body is in the air, or touches the ground and hasn't risen from it yet.
        public bool IsLeaping()
        {
            return Stage == Stages.Flying || Stage == Stages.Landing;
        }

        public void Crouch()
        {
            Stage = Stages.Crouching;
            StartClip();
        }

        // A jump at the end of a run leaves the ground without a crouch.
        public void TakeOff()
        {
            if (Stage != Stages.Crouching || !Character.Animation.IsPlayingCombatClip(Clip))
            {
                StartClip();
            }

            Stage = Stages.Flying;
            FlightProgress = 0f;
        }

        // Progress: the share of the jump done, 0 at its takeoff and 1 at its landing.
        public void Fly(float Progress)
        {
            FlightProgress = Progress;
        }

        public void Land()
        {
            if (Stage == Stages.Flying)
            {
                Stage = Stages.Landing;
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
                if (Stage == Stages.Landing)
                {
                    Stage = Stages.Grounded;
                }

                return;
            }

            if (Stage == Stages.Flying)
            {
                Character.Animation.BodyModel.SetAnimationSeconds(MathHelper.Lerp(TakeoffSeconds, LandingSeconds, FlightProgress));
            }
            else if (Stage == Stages.Landing && Character.Animation.GroundSpeed > WalkingSpeed
                && Character.Animation.BodyModel.AnimationSeconds > LandingSeconds + TouchdownSeconds)
            {
                End();
            }
        }

        private void StartClip()
        {
            Clip = GetClip();
            if (Clip != null)
            {
                Character.Animation.PlayCombatMotion(Clip);
            }
        }

        private string GetClip()
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, "Leap " + Character.Animation.GetHandsName());
        }
    }
}
