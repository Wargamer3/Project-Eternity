using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body on its belly, which crawls on its forearms and its knees: a creature knocked prone in a fight, and anyone where the ceiling is too low to go crouched.
    // Its clips are in Tools/Blender/create_crawling.py.
    public sealed class CrawlMotion
    {
        private enum Stages { Standing, Down, Rising }

        // How far a cycle of the arms takes the body the clips are authored on, which measures this much in its model.
        private const float CycleMeters = .56f;
        private const float BodyUnitsPerMeter = 20.88f;
        // The body that gets up squats on its feet from there: it can go on with its next steps.
        private const float FeetSeconds = .79f;
        private const float FeetEaseSeconds = .3f;

        private readonly PlayerCharacter Character;
        private Stages Stage;
        private string HeldClip;
        private string DownClip;
        private string RiseClip;
        private bool IsCrawling;
        // How far through a cycle the arms are, from 0 to 1.
        private float CycleShare;

        public CrawlMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool OwnsPose()
        {
            return HeldClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == HeldClip;
        }

        // Starts reading, in the background, the clips of a body that goes on its belly.
        public void PrepareClips(string HandsName)
        {
            foreach (string ClipName in new List<string> { "Lie Down ", "Crawl ", "Get Up From Belly " })
            {
                Character.Animation.BodyModel.PrepareAnimation(CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipName + HandsName));
            }
        }

        // Follows the pose the body moves in. True while this motion picks its clip.
        public bool PlayClip(string HandsName, bool IsMoving)
        {
            if (Character.Movement.CurrentPose == Pose.Crawl)
            {
                return LieDown(HandsName, IsMoving);
            }

            if (Stage == Stages.Down)
            {
                return Rise(HandsName);
            }

            if (Stage == Stages.Rising && Character.Animation.IsPlayingCombatClip(RiseClip))
            {
                return true;
            }

            Stage = Stages.Standing;
            return false;
        }

        private bool LieDown(string HandsName, bool IsMoving)
        {
            string FoundClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Lie Down " + HandsName);
            if (FoundClip == null)
            {
                return false;
            }

            if (Stage != Stages.Down)
            {
                Stage = Stages.Down;
                DownClip = FoundClip;
                Character.Animation.PlayCombatMotion(DownClip);
                return true;
            }

            HoldClip(HandsName, IsMoving);
            return true;
        }

        private bool Rise(string HandsName)
        {
            Stage = Stages.Rising;
            RiseClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Get Up From Belly " + HandsName);
            Character.Animation.PlayCombatMotion(RiseClip);
            return true;
        }

        // The body has the clips to lie down and get up.
        public bool CanLieDown(string HandsName)
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, "Lie Down " + HandsName) != null
                && CharacterAnimation.FindClip(Character.Animation.BodyModel, "Get Up From Belly " + HandsName) != null;
        }

        public bool IsGoingDown()
        {
            return Stage == Stages.Down && Character.Animation.IsPlayingCombatClip(DownClip);
        }

        public bool IsGettingUp()
        {
            return Stage == Stages.Rising && Character.Animation.IsPlayingCombatClip(RiseClip);
        }

        // It gets up, and its feet already carry it.
        public bool IsOnFeet()
        {
            return IsGettingUp() && Character.Animation.BodyModel.AnimationSeconds >= FeetSeconds;
        }

        // Another motion cuts the end of the rise.
        public void EndRise()
        {
            Character.Animation.EndCombatMotion(RiseClip, FeetEaseSeconds);
            Stage = Stages.Standing;
        }

        // The body goes on with another motion on the ground, as the guard of a creature knocked prone.
        public void Leave()
        {
            Stage = Stages.Standing;
        }

        // Crawls, or lies still, a body that is already on its belly.
        public void HoldClip(string HandsName, bool IsMoving)
        {
            string ClipName = "Belly Idle ";
            if (IsMoving)
            {
                ClipName = "Crawl ";
            }

            HeldClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipName + HandsName);
            IsCrawling = IsMoving;
            Character.Animation.HoldFightClip(HeldClip);
        }

        // The arms pull the body over the ground it covers, whatever its speed, after the body advanced its clip.
        public void PoseClip(float Seconds)
        {
            if (!IsCrawling || !OwnsPose())
            {
                return;
            }

            float CycleUnits = CycleMeters * BodyUnitsPerMeter * Character.Animation.BodyScale;
            CycleShare = (CycleShare + Character.Animation.GroundSpeed * Seconds / CycleUnits) % 1f;
            Character.Animation.BodyModel.SetAnimationSeconds(CycleShare * Character.Animation.BodyModel.AnimationDuration(HeldClip));
        }
    }
}
