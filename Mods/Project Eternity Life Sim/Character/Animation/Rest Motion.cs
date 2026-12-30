using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body that sits on the ground or lies on its back. It goes from a posture to the next with a clip of its own, whatever the keys ask meanwhile.
    // Its clips are in Tools/Blender/create_resting.py.
    public sealed class RestMotion
    {
        // A body that has barely begun to bend stands up again at once.
        private const float BendingSeconds = .3f;
        // The feet carry a body that gets up from there: it can go on with its next steps.
        private const float SeatFeetSeconds = .66f;
        private const float BackFeetSeconds = 1.04f;
        private const float FeetEaseSeconds = .3f;
        // How high the joints of the thighs are in the clip of a body on its back, and how much deeper than this the back of another body can be. In meters of the model.
        private const float ClipDepthMeters = .03f;
        private const float DeepestLiftMeters = .12f;
        // The back gets to the ground from there, in the clip that lays it down.
        private const float BackSeconds = .5f;
        private const float LiftRate = 9f;

        private readonly PlayerCharacter Character;
        // The posture the body is in, or goes to.
        private RestMoves.Postures ShownPosture;
        private string PassageClip;
        private string HeldClip;
        private float FeetSeconds;
        private LifeSimModel MeasuredBody;
        // How much higher than in the clip a body of its own depth lies, in units of its model, and how much of it shows.
        private float BackLift;
        private float LiftShare;

        public RestMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool OwnsPose()
        {
            return HeldClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == HeldClip;
        }

        // Starts reading, in the background, the clips of a body that sits down.
        public void PrepareClips(string HandsName)
        {
            PrepareClips(new List<string> { "Sit On Ground ", "Ground Sitting Idle ", "Get Up From Sitting " }, HandsName);
        }

        // The body has the clip that takes it to the posture, and it has been read.
        public bool CanPass(RestMoves.Postures WantedPosture, string HandsName)
        {
            string Clip = CharacterAnimation.FindClip(Character.Animation.BodyModel, GetPassageName(ShownPosture, WantedPosture) + HandsName);
            return Clip != null && Character.Animation.BodyModel.HasReadAnimation(Clip);
        }

        // How much higher than in its clip the body is drawn, for its back to rest on the ground instead of under it.
        public float GetLift()
        {
            return BackLift * LiftShare * Character.Animation.BodyScale;
        }

        public void Advance(float Seconds)
        {
            float WantedShare = 0f;
            if (ShownPosture == RestMoves.Postures.OnBack && (!IsPassing() || Character.Animation.BodyModel.AnimationSeconds >= BackSeconds))
            {
                WantedShare = 1f;
            }

            LiftShare += (WantedShare - LiftShare) * (1f - MathF.Exp(-LiftRate * Seconds));
        }

        // Follows the posture the character takes. True while this motion picks the clip.
        public bool PlayClip(string HandsName)
        {
            if (IsPassing())
            {
                return true;
            }

            if (ShownPosture != RestMoves.Postures.Standing && !IsThere())
            {
                // Something else has moved the body since, as a blow.
                ShownPosture = RestMoves.Postures.Standing;
            }

            RestMoves.Postures Posture = Character.Movement.GroundMoves.Rest.GetPosture();
            if (Posture != ShownPosture)
            {
                Pass(Posture, HandsName);
                return true;
            }

            if (Posture == RestMoves.Postures.Standing)
            {
                return false;
            }

            string IdleName = "Ground Sitting Idle ";
            if (Posture == RestMoves.Postures.OnBack)
            {
                IdleName = "Back Lying Idle ";
            }

            HeldClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, IdleName + HandsName);
            Character.Animation.HoldFightClip(HeldClip);
            return true;
        }

        private void Pass(RestMoves.Postures Posture, string HandsName)
        {
            FeetSeconds = SeatFeetSeconds;
            if (ShownPosture == RestMoves.Postures.OnBack)
            {
                FeetSeconds = BackFeetSeconds;
            }

            PassageClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, GetPassageName(ShownPosture, Posture) + HandsName);
            ShownPosture = Posture;
            Character.Animation.PlayCombatMotion(PassageClip);
            if (Posture == RestMoves.Postures.Sitting)
            {
                MeasureBack();
                PrepareClips(new List<string> { "Lie On Back ", "Back Lying Idle ", "Sit Up From Back ", "Get Up From Back " }, HandsName);
            }
        }

        // Once for each body it wears, before the clip poses it.
        private void MeasureBack()
        {
            if (MeasuredBody == Character.Animation.BodyModel)
            {
                return;
            }

            MeasuredBody = Character.Animation.BodyModel;
            float ClipDepth = ClipDepthMeters * ClipWay.BodyUnitsPerMeter;
            float Lift = BackDepth.Measure(MeasuredBody, ClipDepth) - ClipDepth;
            BackLift = Math.Clamp(Lift, 0f, DeepestLiftMeters * ClipWay.BodyUnitsPerMeter);
        }

        // The body goes from a posture to another.
        public bool IsPassing()
        {
            return Character.Animation.IsPlayingCombatClip(PassageClip);
        }

        // It rests, or it isn't on its feet yet.
        public bool IsDown()
        {
            return ShownPosture != RestMoves.Postures.Standing || (IsPassing() && !IsOnFeet());
        }

        // It gets up, and its feet already carry it.
        public bool IsOnFeet()
        {
            return ShownPosture == RestMoves.Postures.Standing && IsPassing() && Character.Animation.BodyModel.AnimationSeconds >= FeetSeconds;
        }

        // Another motion cuts the end of the rise.
        public void EndRise()
        {
            Character.Animation.EndCombatMotion(PassageClip, FeetEaseSeconds);
        }

        // The character has something else to do: a body that was only starting to sit down doesn't go any lower.
        public void GiveUpSitting()
        {
            if (ShownPosture == RestMoves.Postures.Sitting && IsPassing() && !HasBent())
            {
                ShownPosture = RestMoves.Postures.Standing;
                EndRise();
            }
        }

        private bool HasBent()
        {
            bool SitsUp = PassageClip.StartsWith("Sit Up", StringComparison.Ordinal);
            return SitsUp || Character.Animation.BodyModel.AnimationSeconds >= BendingSeconds;
        }

        private bool IsThere()
        {
            string ActiveClip = Character.Animation.BodyModel.ActiveAnimationName;
            return ActiveClip == PassageClip || ActiveClip == HeldClip;
        }

        private void PrepareClips(List<string> ListClipName, string HandsName)
        {
            foreach (string ClipName in ListClipName)
            {
                Character.Animation.BodyModel.PrepareAnimation(CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipName + HandsName));
            }
        }

        private static string GetPassageName(RestMoves.Postures From, RestMoves.Postures To)
        {
            if (To == RestMoves.Postures.OnBack)
            {
                return "Lie On Back ";
            }

            if (To == RestMoves.Postures.Sitting)
            {
                if (From == RestMoves.Postures.OnBack)
                {
                    return "Sit Up From Back ";
                }

                return "Sit On Ground ";
            }

            if (From == RestMoves.Postures.OnBack)
            {
                return "Get Up From Back ";
            }

            return "Get Up From Sitting ";
        }
    }
}
