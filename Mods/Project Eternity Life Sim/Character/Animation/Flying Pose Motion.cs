namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of a character that flies: upright while it holds its place in the air, and leaning into its flight while it moves.
    // The clips are in Tools/Blender/create_leap_and_flight.py. What the hands carry is posed over them, as on the ground.
    public sealed class FlyingPoseMotion
    {
        private const string HoverClipName = "Fly Hover";
        private const string ForwardClipName = "Fly Forward";

        private readonly PlayerCharacter Character;
        private string FlyingClip;

        public FlyingPoseMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // The jump layers leave the body alone then.
        public bool OwnsPose()
        {
            return FlyingClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == FlyingClip;
        }

        // True while the character flies and this motion picks the clip of its body.
        public bool PlayClip(bool Moving)
        {
            bool WasPosing = OwnsPose();
            FlyingClip = null;
            if (OverworldEncounter.IsHoldingFlight(Character) || (Character.Movement.Flight.Active && Character.Movement.Jumping.Airborne))
            {
                string ClipName = HoverClipName;
                if (Moving)
                {
                    ClipName = ForwardClipName;
                }

                FlyingClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipName);
            }

            if (FlyingClip != null)
            {
                Character.Animation.HoldFightClip(FlyingClip);
                return true;
            }

            // A flight that ends in the air is a fall, which the jump layers pose over the standing body.
            if (WasPosing)
            {
                Character.Animation.HoldFightClip(CharacterAnimation.FindClip(Character.Animation.BodyModel, "Idle"));
            }

            return false;
        }
    }
}
