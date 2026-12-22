using System;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CheckpointAnimation
    {
        private readonly SorcererStreetMap Map;
        private WorldAnimation IntroAnimation;

        public double Seconds { get; private set; }

        public bool IsIntro
        {
            get
            {
                return Seconds < IntroDuration;
            }
        }

        public double PopupSeconds
        {
            get
            {
                return Seconds - IntroDuration;
            }
        }

        private double IntroDuration
        {
            get
            {
                if (IntroAnimation != null)
                {
                    return IntroAnimation.Duration;
                }

                return 1;
            }
        }

        public int IntroAlpha
        {
            get
            {
                if (IntroAnimation != null)
                {
                    return IntroAnimation.AnimationOrigin.Alpha;
                }

                return Convert.ToInt32(Math.Sin(Seconds * MathHelper.Pi) * 255);
            }
        }

        public CheckpointAnimation(SorcererStreetMap Map, string AnimationName)
        {
            this.Map = Map;
            if (Map.Content != null && !Map.IsServer)
            {
                IntroAnimation = Map.WorldAnimations.StartAnimation(Map.WorldAnimations.GetAnimationPath(AnimationName));
                IntroAnimation.AdvanceTo(0);
                Map.ActiveCheckpointAnimation = this;
            }
        }

        public void Update(GameTime gameTime)
        {
            Seconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (IntroAnimation != null && IsIntro)
            {
                IntroAnimation.AdvanceTo(Seconds);
            }
        }

        public void Unload()
        {
            if (IntroAnimation != null)
            {
                Map.WorldAnimations.StopAnimation(IntroAnimation);
                IntroAnimation = null;
                Map.ActiveCheckpointAnimation = null;
            }
        }
    }
}
