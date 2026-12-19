using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The picture right of a menu list, its scene's Image widget: the current entry's logo, set by the scene's ListIndexChanged sequence
    /// with FISeqAct_SetImageSource, which then fades it in again from 0 over half a second. The main menus' logo box keeps the logo's two to one
    /// shape. The training menus' Trainingpic shows its pictures in the rounded box of their material, Box_Mat, square as the pictures are.
    /// An entry without a logo, as the options' entries, shows nothing, as 99_Options has no Image widget.
    /// </summary>
    public class RacingMenuPicture
    {
        public const float LogoLeft = 0.4375f * 1280f;
        public const float LogoTop = 0.211112f * 720f;
        public const float LogoRight = 0.977501f * 1280f;
        public const float LogoBottom = 0.691112f * 720f;

        private readonly float Left;
        private readonly float Top;
        private readonly float Right;
        private readonly float Bottom;
        private readonly bool IsInPictureBox;
        private readonly RacingMenuFadeIn FadeIn;
        private Texture2D sprLogo;

        public RacingMenuPicture(float Left, float Top, float Right, float Bottom, bool IsInPictureBox)
        {
            this.Left = Left;
            this.Top = Top;
            this.Right = Right;
            this.Bottom = Bottom;
            this.IsInPictureBox = IsInPictureBox;
            sprLogo = null;
            FadeIn = new RacingMenuFadeIn(0.0007f, 0.48999f, 4.89278f);
        }

        public void ShowLogo(Texture2D sprNewLogo)
        {
            sprLogo = sprNewLogo;
            FadeIn.Restart();
        }

        public void Update(float DeltaTime)
        {
            FadeIn.Update(DeltaTime);
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art)
        {
            if (sprLogo == null)
            {
                return;
            }

            if (IsInPictureBox)
            {
                Art.UsePictureBox();
            }
            else
            {
                Art.UsePicture();
            }

            RacingMenuArt.DrawFaces(g, sprLogo, new Rectangle(0, 0, sprLogo.Width, sprLogo.Height), Left, Top, Right, Bottom, 0f, FadeIn.GetOpacity());
        }
    }
}
