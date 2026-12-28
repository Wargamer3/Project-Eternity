using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body that slides on its hip, one leg ahead, as a runner into a low passage. The seconds are the ones of its clips, in Tools/Blender/create_rolls_and_slides.py.
    public sealed class SlideMotion
    {
        private static readonly ClipWay SlideWay = new ClipWay(1f, .05f, new List<float>
            { 0f, .017f, .033f, .055f, .08f, .10f, .107f, .113f, .12f, .127f, .133f, .14f, .233f, .327f, .42f, .527f, .634f, .733f, .796f, .858f, .92f, .936f, .952f, .968f, .984f, 1f });
        // The body lies on its hip from there.
        private const float DownSeconds = .25f;
        // The body gets up from there.
        private const float RiseSeconds = .55f;
        // It stands on the leg ahead: it can go on with its next steps, or another move.
        private const float StepSeconds = .90f;
        private const float StepEaseSeconds = .25f;

        private readonly PlayerCharacter Character;
        private readonly CarryingClip Rise;
        private bool IsDown;
        private string Clip;

        public SlideMotion(PlayerCharacter Character)
        {
            this.Character = Character;
            Rise = new CarryingClip(Character, SlideWay);
        }

        // Starts reading the clip in the background.
        public void PrepareClips(string HandsName)
        {
            Character.Animation.BodyModel.PrepareAnimation(GetClip(HandsName));
        }

        // The body has the clip, and it has been read.
        public bool CanBegin()
        {
            if (Character.Animation.BodyModel == null)
            {
                return false;
            }

            string FoundClip = GetClip(Character.Animation.GetHandsName());
            return FoundClip != null && Character.Animation.BodyModel.HasReadAnimation(FoundClip);
        }

        // Starts with the slide of the body. It goes on crouched after it, or gets up where there is room.
        public void PlayClip(string HandsName)
        {
            if (Character.Movement.IsSliding && !IsDown)
            {
                IsDown = true;
                Clip = GetClip(HandsName);
                if (Clip != null)
                {
                    Character.Animation.PlayCombatMotion(Clip);
                }
            }
            else if (!Character.Movement.IsSliding && IsDown)
            {
                IsDown = false;
                if (Character.Movement.CurrentPose == Pose.Crouch)
                {
                    Character.Movement.Sneak.StartCrouched();
                    Character.Animation.EndCombatMotion(Clip);
                }
                else if (Character.Animation.IsPlayingCombatClip(Clip))
                {
                    GetUp();
                }
            }
        }

        private void GetUp()
        {
            float StartSeconds = System.Convert.ToSingle(Character.Animation.BodyModel.AnimationSeconds);
            // The body only waits between the two.
            if (StartSeconds > DownSeconds)
            {
                StartSeconds = RiseSeconds;
            }

            Rise.Follow(Clip, StartSeconds);
        }

        // Its slide just ended, or it is still getting up from it.
        public bool IsGettingUp()
        {
            return (IsDown && !Character.Movement.IsSliding) || Rise.IsPlaying();
        }

        public bool CanStep()
        {
            return !IsGettingUp() || (Rise.IsPlaying() && Rise.GetSeconds() >= StepSeconds);
        }

        // How fast the body goes as it gets up, in units per second.
        public float GetSpeed()
        {
            return Rise.GetSpeed();
        }

        // Another move cuts the slide, or the end of it.
        public void End()
        {
            IsDown = false;
            Rise.End(StepEaseSeconds);
            Character.Animation.EndCombatMotion(Clip, StepEaseSeconds);
        }

        // Keeps the body on the ground for as long as it slides, then gets it up over the ground it covers, after it advanced its clip.
        public void PoseClip(float Seconds)
        {
            if (IsDown && Character.Animation.IsPlayingCombatClip(Clip) && Character.Animation.BodyModel.AnimationSeconds > RiseSeconds)
            {
                Character.Animation.BodyModel.SetAnimationSeconds(RiseSeconds);
            }

            Rise.Pose(Seconds);
        }

        private string GetClip(string HandsName)
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, "Slide " + HandsName);
        }
    }
}
