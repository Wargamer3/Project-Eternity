using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A movie a story event plays (LoadMovie) with the subtitles its script gives it (_SET_MOVIE_CC); the event waits for its end. Start leaves it, which the
    /// game itself does not allow.
    /// </summary>
    public class StoryEventMovie
    {
        private const int CaptionCount = 18;
        private const float FramesPerSecond = 30f;
        private const int LeaveTicks = 20;

        /// <summary>
        /// Where a subtitle is on the screen (CalcAutoPosSet): in the middle, near the bottom.
        /// </summary>
        private const float CaptionHeightRate = 0.95f;
        private const int CaptionColor = 128;

        private readonly DarkCloud2MoviePlayer Player;
        private readonly BrightSky2Interface Interface;
        private readonly StoryEventFade Fade;
        private readonly string[] ArrayCaption;
        private readonly int[] ArrayCaptionStart;
        private readonly int[] ArrayCaptionLength;
        private bool AreCaptionsOn;

        /// <summary>
        /// The Options hide the subtitles whatever the event asks.
        /// </summary>
        public bool AreCaptionsHidden;
        private bool IsLeaving;
        private bool _IsShown;

        public StoryEventMovie(DarkCloud2MoviePlayer Player, BrightSky2Interface Interface, StoryEventFade Fade)
        {
            this.Player = Player;
            this.Interface = Interface;
            this.Fade = Fade;
            ArrayCaption = new string[CaptionCount];
            ArrayCaptionStart = new int[CaptionCount];
            ArrayCaptionLength = new int[CaptionCount];
            IsLeaving = false;
            _IsShown = false;
            AreCaptionsHidden = false;
            SetCaptions(false);
        }

        public bool IsShown
        {
            get
            {
                return _IsShown;
            }
        }

        /// <summary>
        /// Turned off, the subtitles are forgotten.
        /// </summary>
        public void SetCaptions(bool AreCaptionsOn)
        {
            this.AreCaptionsOn = AreCaptionsOn;
            if (AreCaptionsOn)
            {
                return;
            }

            for (int C = 0; C < CaptionCount; ++C)
            {
                ArrayCaption[C] = string.Empty;
                ArrayCaptionStart[C] = 0;
                ArrayCaptionLength[C] = 0;
            }
        }

        /// <summary>
        /// A subtitle shown from a frame of the movie, for a number of frames.
        /// </summary>
        public void SetCaption(int CaptionIndex, int StartFrame, string Caption, int FrameCount)
        {
            if (CaptionIndex < 0 || CaptionIndex >= CaptionCount)
            {
                return;
            }

            ArrayCaption[CaptionIndex] = Caption;
            ArrayCaptionStart[CaptionIndex] = StartFrame;
            ArrayCaptionLength[CaptionIndex] = FrameCount;
        }

        /// <summary>
        /// Starts a movie by the name of its file, and tells whether it was imported.
        /// </summary>
        public bool Start(string MovieName)
        {
            if (!Player.HasMovie(MovieName))
            {
                return false;
            }

            Player.Play(MovieName);
            IsLeaving = false;
            _IsShown = true;
            return true;
        }

        public void Stop()
        {
            if (_IsShown)
            {
                Player.Stop();
                _IsShown = false;
            }
        }

        /// <summary>
        /// The screen stays black after the movie, until the script lights it again.
        /// </summary>
        public void Step(StoryEventPad Pad)
        {
            if (Pad.IsStartPressed && !IsLeaving)
            {
                IsLeaving = true;
                Fade.FadeOut(LeaveTicks, Vector3.Zero);
            }

            Fade.Step();
            if (Player.CheckEnd() || (IsLeaving && Fade.IsEnd))
            {
                Stop();
                Fade.FadeOut(1, Vector3.Zero);
                Fade.Step();
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Player.Draw(g);
            string Caption = GetShownCaption((int)(Player.Position * FramesPerSecond));
            if (Caption == string.Empty)
            {
                return;
            }

            int FullWidth = Interface.Font.GetTextWidth(Caption);
            int CaptionTop = (int)((BrightSky2Interface.ScreenHeight - MessageFont.LineHeight) * CaptionHeightRate);
            Interface.Begin(g, false);
            Interface.Font.DrawText(g, Caption, (BrightSky2Interface.ScreenWidth - FullWidth) / 2, CaptionTop, CaptionColor, CaptionColor, CaptionColor, CaptionColor);
            g.End();
        }

        private string GetShownCaption(int Frame)
        {
            string Caption = string.Empty;
            for (int C = 0; AreCaptionsOn && !AreCaptionsHidden && C < CaptionCount; ++C)
            {
                if (ArrayCaptionStart[C] <= Frame && Frame <= ArrayCaptionStart[C] + ArrayCaptionLength[C])
                {
                    Caption = ArrayCaption[C];
                }
            }

            return Caption;
        }
    }
}
