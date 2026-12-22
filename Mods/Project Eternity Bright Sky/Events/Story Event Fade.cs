using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The colour a story event lays over the whole screen (CFadeInOut): out covers it in the ticks asked for, in uncovers it. A cover keeps its place
    /// until the next one.
    /// </summary>
    public class StoryEventFade
    {
        private const float FullCover = 128f;

        private enum FadeModes { None, In, Out }

        private FadeModes FadeMode;
        private float Alpha;
        private float Speed;
        private bool _IsEnd;
        private Vector3 Tint;

        public StoryEventFade()
        {
            Clear();
        }

        public void Clear()
        {
            FadeMode = FadeModes.None;
            Alpha = 0f;
            Speed = 0f;
            _IsEnd = true;
            Tint = Vector3.Zero;
        }

        public bool IsEnd
        {
            get
            {
                return _IsEnd;
            }
        }

        /// <summary>
        /// The cover's opacity, 0 to 1.
        /// </summary>
        public float Opacity
        {
            get
            {
                return Alpha / FullCover;
            }
        }

        /// <summary>
        /// The cover's colour, 128 full.
        /// </summary>
        public Vector3 CoverColor
        {
            get
            {
                return Tint;
            }
        }

        public void FadeIn(int TickCount, Vector3 Tint)
        {
            if (FadeMode == FadeModes.None)
            {
                Alpha = FullCover;
            }

            Start(FadeModes.In, TickCount, Tint);
        }

        public void FadeOut(int TickCount, Vector3 Tint)
        {
            if (FadeMode == FadeModes.None)
            {
                Alpha = 0f;
            }

            Start(FadeModes.Out, TickCount, Tint);
        }

        private void Start(FadeModes NewMode, int TickCount, Vector3 Tint)
        {
            FadeMode = NewMode;
            this.Tint = Tint;
            _IsEnd = false;
            Speed = FullCover;
            if (TickCount > 0)
            {
                Speed = FullCover / TickCount;
            }
        }

        public void Step()
        {
            switch (FadeMode)
            {
                case FadeModes.In:
                    Alpha -= Speed;
                    if (Alpha <= 0f)
                    {
                        Alpha = 0f;
                        FadeMode = FadeModes.None;
                        _IsEnd = true;
                    }

                    break;

                case FadeModes.Out:
                    Alpha += Speed;
                    if (Alpha >= FullCover)
                    {
                        Alpha = FullCover;
                        _IsEnd = true;
                    }

                    break;
            }
        }
    }
}
