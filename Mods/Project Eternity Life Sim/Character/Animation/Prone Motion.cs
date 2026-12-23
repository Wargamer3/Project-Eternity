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
        public bool PlayClip(string HandsName)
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
                return PlayGroundClip(HandsName);
            }

            if (Stage == Stages.OnGround)
            {
                return Rise(HandsName);
            }

            return false;
        }

        private bool PlayGroundClip(string HandsName)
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
                Character.Animation.HoldFightClip(GuardClip);
            }

            return true;
        }

        // The body gets back on its feet. False when it has no clip for it.
        public bool Rise(string HandsName)
        {
            RiseClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Stand Up " + HandsName);
            if (RiseClip == null)
            {
                Stage = Stages.Standing;
                return false;
            }

            Stage = Stages.Rising;
            Character.Animation.PlayCombatMotion(RiseClip);
            return true;
        }

        // The body dropped to the ground another way, as when it falls unconscious.
        public void LieDown()
        {
            Stage = Stages.OnGround;
        }
    }
}
