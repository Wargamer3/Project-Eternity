namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The clip of a body it carries along the ground, as a roll: the ground the body covers advances the clip, whatever its speed, so that it never slides.
    public sealed class CarryingClip
    {
        // A body slower than this isn't carried by its move anymore: the clip goes on by itself.
        private const float SlowestSpeed = .25f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Character;
        private readonly ClipWay Way;
        // Null when the body doesn't play it.
        private string Clip;
        private float CoveredUnits;

        public CarryingClip(PlayerCharacter Character, ClipWay Way)
        {
            this.Character = Character;
            this.Way = Way;
        }

        public bool IsPlaying()
        {
            return Clip != null && Character.Animation.IsPlayingCombatClip(Clip);
        }

        // From where in the clip, in seconds, the ground advances it. The body already plays it.
        public void Follow(string Clip, float StartSeconds)
        {
            this.Clip = Clip;
            CoveredUnits = Way.GetShare(StartSeconds) * Way.GetUnits(Character.Animation.BodyScale);
            Character.Animation.BodyModel.SetAnimationSeconds(StartSeconds);
        }

        // After the body advanced its clip.
        public void Pose(float Seconds)
        {
            if (!IsPlaying())
            {
                Clip = null;
                return;
            }

            float WayUnits = Way.GetUnits(Character.Animation.BodyScale);
            if (Character.Animation.GroundSpeed < SlowestSpeed)
            {
                CoveredUnits = Way.GetShare(GetSeconds()) * WayUnits;
                return;
            }

            CoveredUnits += Character.Animation.GroundSpeed * Seconds;
            Character.Animation.BodyModel.SetAnimationSeconds(Way.GetSeconds(CoveredUnits / WayUnits));
        }

        public float GetSeconds()
        {
            return System.Convert.ToSingle(Character.Animation.BodyModel.AnimationSeconds);
        }

        // How fast the clip carries the body now by itself, in units per second.
        public float GetSpeed()
        {
            if (!IsPlaying())
            {
                return 0f;
            }

            return Way.GetSpeed(GetSeconds(), Character.Animation.BodyScale);
        }

        // Before the body advances its clip: it leaves the whole pose it showed, shield arm included.
        public void End(float EaseSeconds)
        {
            if (IsPlaying())
            {
                Character.Animation.EndCombatMotion(Clip, EaseSeconds);
            }

            Clip = null;
        }
    }
}
