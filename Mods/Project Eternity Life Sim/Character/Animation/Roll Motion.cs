using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body that rolls over its shoulder in the middle of a move and goes on. Its clips are in Tools/Blender/create_rolls_and_slides.py.
    public sealed class RollMotion
    {
        private static readonly ClipWay RollWay = new ClipWay(1.91f, .05f, new List<float>
            { 0f, .019f, .061f, .124f, .202f, .292f, .389f, .491f, .592f, .677f, .738f, .778f, .812f, .848f, .888f, .928f, .96f, .98f, .99f, .994f, .997f, .998f, 1f, 1f });
        // The body is at its lowest at this share of the way.
        private const float LowestShare = .65f;
        // The feet touch the ground again: another move can start.
        private const float ChainSeconds = .70f;
        // The feet carry the body: one that goes on rises from there into its next steps.
        private const float FeetSeconds = .76f;
        private const float RiseSeconds = .35f;

        private readonly PlayerCharacter Character;
        private readonly CarryingClip Roll;

        public RollMotion(PlayerCharacter Character)
        {
            this.Character = Character;
            Roll = new CarryingClip(Character, RollWay);
        }

        // Starts reading the clip in the background.
        public void PrepareClips()
        {
            if (Character.Animation.BodyModel != null)
            {
                Character.Animation.BodyModel.PrepareAnimation(GetClip());
            }
        }

        // The body has the clip, and it has been read.
        public bool CanBegin()
        {
            return Character.Animation.BodyModel != null && GetClip() != null && Character.Animation.BodyModel.HasReadAnimation(GetClip());
        }

        // How far ahead of a place the roll starts for the body to be at its lowest there.
        public float GetLeadUnits()
        {
            return RollWay.GetUnits(Character.Animation.BodyScale) * LowestShare;
        }

        // The body that is on its way rolls. One without the clip goes on as it was.
        public void Begin()
        {
            if (Character.Animation.BodyModel == null)
            {
                return;
            }

            string Clip = GetClip();
            if (Clip != null)
            {
                Character.Animation.PlayCombatMotion(Clip);
                Roll.Follow(Clip, 0f);
            }
        }

        // True as well once the roll is over.
        public bool IsOnFeet()
        {
            return !Roll.IsPlaying() || Roll.GetSeconds() >= FeetSeconds;
        }

        public bool CanChain()
        {
            return !Roll.IsPlaying() || Roll.GetSeconds() >= ChainSeconds;
        }

        // How fast the body rolls by itself, in units per second.
        public float GetSpeed()
        {
            return Roll.GetSpeed();
        }

        public void End()
        {
            Roll.End(RiseSeconds);
        }

        // Goes on to the next motion once the feet carry the body, before it advances its clip. A roll of the player ends with its move (GroundMoves).
        public void EndOnFeet()
        {
            if (Roll.IsPlaying() && IsOnFeet() && !Character.Movement.GroundMoves.IsMoving())
            {
                End();
            }
        }

        // Keeps the roll in step with the ground, after the body advanced its clip.
        public void PoseClip(float Seconds)
        {
            Roll.Pose(Seconds);
        }

        private string GetClip()
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, "Roll Forward " + Character.Animation.GetHandsName());
        }
    }
}
