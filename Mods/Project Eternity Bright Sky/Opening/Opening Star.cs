using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A moving piece of the Fairy King's explanations (DrawRisingStar and DrawFallingStar, game/title/op_d.cpp), on the game's 448 line frame: one
    /// that rises turning towards a point above the screen, or one that falls straight to the ground. Each starts over once it is there.
    /// </summary>
    public class OpeningStar
    {
        private const float FullAlpha = 128f;
        private const float FadeSpeed = 4f;
        private const float RiseSpeed = 4f;
        private const float RiseTurn = 0.05f;
        private const float RiseTargetY = -107f;
        private const float RiseFadeY = 32f;
        private const float FallSpeed = 3f;
        private const float FallTargetY = 193f;
        private const float FallFadeY = 148f;
        private const float FallFadeStart = 159f;
        private const float FallEndY = 191f;

        private readonly bool IsRising;
        private readonly Vector2 Start;
        private readonly float TargetX;
        private Vector2 _Position;
        private float Heading;
        private int _Alpha;

        public OpeningStar(bool IsRising, Vector2 Start, float TargetX, float Heading)
        {
            this.IsRising = IsRising;
            this.Start = Start;
            this.TargetX = TargetX;
            this.Heading = Heading;
            _Position = Start;
            _Alpha = (int)FullAlpha;
        }

        public Vector2 Position
        {
            get
            {
                return _Position;
            }
        }

        public int Alpha
        {
            get
            {
                return _Alpha;
            }
        }

        public void Step()
        {
            if (IsRising)
            {
                StepRise();
            }
            else
            {
                StepFall();
            }
        }

        private void StepRise()
        {
            float TargetHeading = (float)Math.Atan2(TargetX - _Position.X, RiseTargetY - _Position.Y);
            if (TargetHeading < Heading)
            {
                Heading -= RiseTurn;
            }

            if (TargetHeading > Heading)
            {
                Heading += RiseTurn;
            }

            _Position += new Vector2((float)Math.Sin(Heading), (float)Math.Cos(Heading)) * RiseSpeed;
            _Alpha = (int)FullAlpha;
            if (_Position.Y < RiseFadeY)
            {
                _Alpha = Math.Max((int)(FullAlpha - FadeSpeed * (RiseFadeY - _Position.Y)), 0);
            }

            if (_Position.Y <= 0f)
            {
                _Position = Start;
            }
        }

        private void StepFall()
        {
            float TargetHeading = (float)Math.Atan2(TargetX - _Position.X, FallTargetY - _Position.Y);
            _Position += new Vector2((float)Math.Sin(TargetHeading), (float)Math.Cos(TargetHeading)) * FallSpeed;
            _Alpha = (int)FullAlpha;
            if (_Position.Y > FallFadeY)
            {
                _Alpha = Math.Min(Math.Max((int)(FullAlpha - FadeSpeed * (_Position.Y - FallFadeStart)), 0), (int)byte.MaxValue);
            }

            if (_Position.Y >= FallEndY)
            {
                _Position = Start;
            }
        }
    }
}
