namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of a creature knocked prone: it falls, guards from the ground propped on one hand, and stands up once it isn't prone anymore.
    public sealed class ProneMotion
    {
        private enum Stages { Standing, OnGround, Rising }

        private readonly PlayerCharacter Character;
        private Stages Stage;
        private string GuardClip;
        private string RiseClip;
        // The clip that turned the body over last.
        private string TurnClip;
        private bool IsOnBelly;

        public ProneMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // The creature fights from the ground: a standing clip would snap it back on its feet.
        public bool IsOnGround()
        {
            return Stage == Stages.OnGround;
        }

        // The left hand is on the ground, or still pushes the body up from it.
        public bool PropsLeftHand()
        {
            return Stage != Stages.Standing;
        }

        public bool OwnsPose()
        {
            return GuardClip != null && Stage == Stages.OnGround && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == GuardClip;
        }

        // Follows the prone condition of the creature. True while this motion picks the clip of the body.
        public bool PlayClip(string HandsName, bool IsMoving)
        {
            if (Stage == Stages.Rising)
            {
                if (Character.Animation.IsPlayingCombatClip(RiseClip))
                {
                    return true;
                }

                Stage = Stages.Standing;
            }

            if (Character.Combat.Prone)
            {
                return PlayGroundClip(HandsName, IsMoving);
            }

            if (Stage == Stages.OnGround)
            {
                return Rise(HandsName);
            }

            return false;
        }

        private bool PlayGroundClip(string HandsName, bool IsMoving)
        {
            string FoundGuardClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Prone " + HandsName);
            if (FoundGuardClip == null)
            {
                return false;
            }

            GuardClip = FoundGuardClip;
            if (Stage == Stages.Standing)
            {
                Stage = Stages.OnGround;
                Character.Animation.PlayCombatMotion(CharacterAnimation.FindClip(Character.Animation.BodyModel, "Fall Prone " + HandsName));
            }
            else if (!Character.Animation.CombatMotionPlaying)
            {
                HoldGroundClip(HandsName, IsMoving);
            }
            else if (!Character.Animation.IsPlayingCombatClip(TurnClip))
            {
                // It strikes and flinches from its guard.
                IsOnBelly = false;
            }

            return true;
        }

        // It guards sitting on the ground, and turns over to its belly to crawl.
        private void HoldGroundClip(string HandsName, bool IsMoving)
        {
            if (IsMoving != IsOnBelly && TurnOver(HandsName, IsMoving))
            {
                return;
            }

            if (IsOnBelly)
            {
                Character.Animation.Crawl.HoldClip(HandsName, true);
            }
            else
            {
                Character.Animation.HoldFightClip(GuardClip);
            }
        }

        // False for a body without the clip, which keeps its guard.
        private bool TurnOver(string HandsName, bool GoesOnBelly)
        {
            string ClipName = "Turn Back ";
            if (GoesOnBelly)
            {
                ClipName = "Turn Over ";
            }

            string FoundClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipName + HandsName);
            if (FoundClip == null)
            {
                return false;
            }

            TurnClip = FoundClip;
            IsOnBelly = GoesOnBelly;
            Character.Animation.PlayCombatMotion(TurnClip);
            return true;
        }

        // The body gets back on its feet. False when it has no clip for it.
        public bool Rise(string HandsName)
        {
            RiseClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, Gesture.Get(GestureNames.StandUp).GetMotion(HandsName).ClipName);
            if (IsOnBelly)
            {
                RiseClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Get Up From Belly " + HandsName);
            }

            IsOnBelly = false;
            if (RiseClip == null)
            {
                Stage = Stages.Standing;
                return false;
            }

            Stage = Stages.Rising;
            Character.Animation.PlayCombatMotion(RiseClip);
            return true;
        }

        // The body already lies on its belly: it turns over to its guard.
        public void LieOnBelly()
        {
            Stage = Stages.OnGround;
            IsOnBelly = true;
        }

        // The body dropped to the ground another way, as when it falls unconscious.
        public void LieDown()
        {
            Stage = Stages.OnGround;
            IsOnBelly = false;
        }
    }
}
