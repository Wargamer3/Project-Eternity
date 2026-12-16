using System;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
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
                string AnimationPath = Path.Combine(Map.Content.RootDirectory, "Animations/Sorcerer Street", AnimationName + ".pea");
                IntroAnimation = new WorldAnimation(ContentPaths.GetReadPath(AnimationPath), Map.Content);
                IntroAnimation.AdvanceTo(0);
                Map.ActiveCheckpointAnimation = this;
            }
        }

        public void Update(GameTime GameTime)
        {
            Seconds += GameTime.ElapsedGameTime.TotalSeconds;
            if (IntroAnimation != null && IsIntro)
            {
                IntroAnimation.AdvanceTo(Seconds);
            }
        }

        public void Unload()
        {
            if (IntroAnimation != null)
            {
                IntroAnimation.Unload();
                IntroAnimation = null;
                Map.ActiveCheckpointAnimation = null;
            }
        }
    }
}
