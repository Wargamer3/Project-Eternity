using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A flat picture of the _IMG_SET_ functions (CEventSprite), such as a dungeon's title: a part of a picture put on the game's screen, whose opacity
    /// comes and goes.
    /// </summary>
    public class StoryEventPicture
    {
        private const int FullIntensity = 128;

        public Texture2D Picture;
        public Rectangle Source;
        public Rectangle Place;
        public Color Tint;
        public bool IsShown;
        private int Opacity;
        private int FadeOpacity;
        private int FadeTicks;
        private bool IsFading;

        public StoryEventPicture()
        {
            Clear();
        }

        public void Clear()
        {
            Picture = null;
            Source = Rectangle.Empty;
            Place = Rectangle.Empty;
            Tint = Color.White;
            IsShown = false;
            Opacity = 0;
            FadeOpacity = 0;
            FadeTicks = 0;
            IsFading = false;
        }

        /// <summary>
        /// _IMG_SET_COLOR: each part full at 128.
        /// </summary>
        public void SetColor(Vector3 NewColor, int NewOpacity)
        {
            Tint = new Color(NewColor / FullIntensity);
            Opacity = NewOpacity;
        }

        /// <summary>
        /// _IMG_SET_FADE: to full or to nothing over the ticks.
        /// </summary>
        public void SetFade(bool IsFadeIn, int TickCount)
        {
            FadeOpacity = 0;
            if (IsFadeIn)
            {
                FadeOpacity = FullIntensity;
            }

            FadeTicks = TickCount;
            IsFading = true;
        }

        public void Step()
        {
            if (!IsFading)
            {
                return;
            }

            if (FadeTicks <= 0)
            {
                Opacity = FadeOpacity;
                IsFading = false;
                return;
            }

            Opacity += (FadeOpacity - Opacity) / (FadeTicks + 1);
            --FadeTicks;
        }

        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            if (!IsShown || Picture == null || Opacity <= 0)
            {
                return;
            }

            Interface.DrawStretch(g, Picture, Place.X, Place.Y, Place.Width, Place.Height, Source.X, Source.Y, Source.Width, Source.Height,
                Tint * MathHelper.Min(1f, Opacity / (float)FullIntensity));
        }
    }
}
