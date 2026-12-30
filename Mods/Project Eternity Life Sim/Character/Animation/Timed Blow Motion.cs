using System;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A blow made in the time the rules give it, as in the arena: the body strikes when the blow lands, whatever its gesture takes, then follows through until its next one.
    public sealed class TimedBlowMotion
    {
        // With more time than the gesture takes, the body winds up to this part of the way, holds, and strikes at the last moment.
        private const double RaisedShare = .55d;
        // The part of the wait the winding up takes.
        private const double RaisingShare = .6d;
        // How long the body takes to go on with its blow on the legs it now has.
        private const float ChangeSeconds = .25f;
        // Before and after the blow lands, the weapon goes too fast to change.
        private const double ComingDownSeconds = .2d;

        private readonly PlayerCharacter Character;
        private Weapon BlowWeapon;
        private GestureMotion Motion;
        private double WindupSeconds;
        private double SecondsSinceStart;
        // The legs go on with their steps under the blow.
        private bool IsOverSteps;

        public TimedBlowMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        private static GestureMotion GetUsualMotion(Weapon UsedWeapon)
        {
            // The traits give the weapon its damage type.
            UsedWeapon.EnsureTraits();
            WeaponTechnique Technique = UsedWeapon.GetTechnique();
            return Gesture.Get(Technique.Blow.GetUsual(UsedWeapon.DamageType)).GetMotion(Technique.GetHandsName(UsedWeapon.HandType));
        }

        // Starts reading the clip of the blow, in the background, for the first one to show at once.
        public void PrepareClip(GltfModel Body)
        {
            Weapon HeldWeapon = Character.Combat.CurrentWeapon();
            if (HeldWeapon != null)
            {
                Body.PrepareAnimation(CharacterAnimation.FindClip(Body, GetUsualMotion(HeldWeapon).ClipName));
            }
        }

        // WindupSeconds: how long until the blow lands.
        public void Begin(double WindupSeconds)
        {
            this.WindupSeconds = WindupSeconds;
            SecondsSinceStart = 0d;
            BlowWeapon = Character.Combat.CurrentWeapon();
            Motion = Character.Animation.GetKnownMotion(BlowWeapon, GetUsualMotion(BlowWeapon));
            IsOverSteps = Character.Animation.IsTakingSteps();
            Play();
            BlowEffects.ShowSwing(Character, BlowWeapon, Convert.ToSingle(WindupSeconds));
        }

        public void Advance(double Seconds)
        {
            if (!IsPlaying())
            {
                return;
            }

            SecondsSinceStart += Seconds;
            // A body that starts or stops walking goes on with its blow. One that jumps waits to be on the ground again, and one whose weapon comes down for its blow to land.
            bool IsComingDown = Math.Abs(SecondsSinceStart - WindupSeconds) < ComingDownSeconds;
            if (!IsComingDown && Character.Movement.CurrentPose != Pose.MidAir && Character.Animation.IsTakingSteps() != IsOverSteps)
            {
                IsOverSteps = !IsOverSteps;
                Play();
                Character.Animation.StartCombatTransition(ChangeSeconds);
            }

            ShowClipSeconds();
        }

        private void Play()
        {
            if (IsOverSteps)
            {
                Character.Animation.PlayBlowOverSteps(BlowWeapon, Motion);
            }
            else
            {
                Character.Animation.PlayActionAttack(BlowWeapon, Motion);
            }

            ShowClipSeconds();
        }

        private void ShowClipSeconds()
        {
            if (IsOverSteps)
            {
                Character.Animation.StepBlow.SetSeconds(GetClipSeconds());
            }
            else
            {
                Character.Animation.SetActionClipSeconds(GetClipSeconds());
            }
        }

        // True while the blow poses the legs too.
        public bool OwnsBody()
        {
            return !IsOverSteps && IsPlaying();
        }

        // Where the gesture is: the blow lands at the end of the windup.
        private double GetClipSeconds()
        {
            double Length = Motion.ContactSeconds - Motion.StartSeconds;
            if (SecondsSinceStart >= WindupSeconds)
            {
                return Motion.ContactSeconds + SecondsSinceStart - WindupSeconds;
            }

            if (Length >= WindupSeconds)
            {
                return Motion.StartSeconds + SecondsSinceStart * Length / WindupSeconds;
            }

            double StrikingSeconds = Length * (1d - RaisedShare);
            double WaitSeconds = WindupSeconds - StrikingSeconds;
            if (SecondsSinceStart >= WaitSeconds)
            {
                return Motion.ContactSeconds - WindupSeconds + SecondsSinceStart;
            }

            double Share = Math.Min(1d, SecondsSinceStart / (WaitSeconds * RaisingShare));
            return Motion.StartSeconds + Length * RaisedShare * Share * (2d - Share);
        }

        // False once the gesture is over, or for a body without a clip for it.
        public bool IsPlaying()
        {
            return BlowWeapon != null && Character.Animation.IsStrikingWith(BlowWeapon);
        }

        // The legs take the body back.
        public void Stop()
        {
            if (IsOverSteps)
            {
                Character.Animation.StepBlow.Stop();
            }
            else if (IsPlaying())
            {
                Character.Animation.EndActionMotion();
            }

            BlowWeapon = null;
        }
    }
}
