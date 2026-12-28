using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of a character on something narrow (BeamMoves): its arms out, one foot before the other. Its clips are in Tools/Blender/create_balancing_clips.py.
    public sealed class BeamMotion
    {
        private const float LeaveEaseSeconds = .25f;

        private readonly PlayerCharacter Character;
        // Null when it isn't on one.
        private string ShownClip;

        public BeamMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool OwnsPose()
        {
            return ShownClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == ShownClip;
        }

        // Starts reading the clips in the background.
        public void PrepareClips(string HandsName)
        {
            LifeSimModel Body = Character.Animation.BodyModel;
            foreach (string ClipName in new List<string> { "Idle Left", "Idle Right", "Walk", "Trot", "Turn Left", "Turn Right", "Wobble" })
            {
                string Clip = GetClip(ClipName, HandsName);
                if (Clip != null)
                {
                    Body.PrepareAnimation(Clip);
                }
            }
        }

        // True while this motion picks the clip of the body.
        public bool PlayClip(string HandsName)
        {
            BeamMoves Moves = Character.Movement.GroundMoves.Beam;
            string Clip = null;
            if (Moves.IsTaken())
            {
                Clip = GetClip(GetClipName(Moves), HandsName);
            }

            if (Clip == null)
            {
                if (OwnsPose())
                {
                    Character.Animation.StartCombatTransition(LeaveEaseSeconds);
                }

                ShownClip = null;
                return false;
            }

            ShownClip = Clip;
            Character.Animation.HoldFightClip(Clip);
            return true;
        }

        // After the body advanced its clip: it is where its step is.
        public void PoseClip()
        {
            BeamMoves Moves = Character.Movement.GroundMoves.Beam;
            if (!OwnsPose() || Moves.Step == BeamMoves.Steps.Waits)
            {
                return;
            }

            float Share = Moves.StepShare;
            if (Moves.Step == BeamMoves.Steps.Walks || Moves.Step == BeamMoves.Steps.Trots)
            {
                // Each of its clips has two steps, from the left foot ahead.
                Share *= .5f;
                if (!Moves.LeadsLeft)
                {
                    Share += .5f;
                }
            }

            Character.Animation.BodyModel.SetAnimationSeconds(Share * Character.Animation.BodyModel.AnimationDuration(ShownClip));
        }

        private string GetClip(string ClipName, string HandsName)
        {
            return CharacterAnimation.FindClip(Character.Animation.BodyModel, "Beam " + ClipName + " " + HandsName);
        }

        private static string GetClipName(BeamMoves Moves)
        {
            string LeadingSide = "Right";
            if (Moves.LeadsLeft)
            {
                LeadingSide = "Left";
            }

            switch (Moves.Step)
            {
                case BeamMoves.Steps.Walks:
                    return "Walk";

                case BeamMoves.Steps.Trots:
                    return "Trot";

                case BeamMoves.Steps.Turns:
                    return "Turn " + LeadingSide;

                case BeamMoves.Steps.Wobbles:
                    return "Wobble";

                default:
                    return "Idle " + LeadingSide;
            }
        }
    }
}
