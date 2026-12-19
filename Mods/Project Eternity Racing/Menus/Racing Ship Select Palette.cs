using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The craft selection's mini palette, the original's MiniPaintSelect drawn as FIUIPaintSelectPresenter does: thirteen 32 pixel swatches a row
    /// from the palette's top left, the selected one under the selection marker of the gloss sheet, and the LB and RB buttons beside it, LB against
    /// its left and RB from its right, inline buttons of the skin's default text style, centred in their labels' height. The palette is docked to the tiles' list, from 22 percent of its width to 23 percent before its end.
    /// </summary>
    public class RacingShipSelectPalette
    {
        private const string MarkerSheetPath = "Racing/Menus/Gloss Paints";
        private const float PaletteLeft = 481.87854f;
        private const float PaletteTop = 0.67778f * 720f;
        private const float PaletteRight = 896.57855f;
        private const float SwatchSize = 32f;
        private const int SwatchesPerRow = 13;
        private const float ButtonTop = 0.65556f * 720f;
        private const float ButtonBottom = 0.74444f * 720f;

        private static readonly Rectangle MarkerSource = new Rectangle(224, 224, 32, 32);

        private readonly Texture2D sprMarkerSheet;

        public RacingShipSelectPalette(ContentManager Content)
        {
            sprMarkerSheet = Content.Load<Texture2D>(MarkerSheetPath);
        }

        /// <summary>
        /// Draws the swatches and the marker at the palette's opacity, moved up by its bounce, and the buttons at theirs.
        /// </summary>
        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, List<RacingPaintSwatch> ListPaint, int SelectedIndex, float PaletteOpacity, float RaiseOffset, float ButtonOpacity)
        {
            float Top = PaletteTop - RaiseOffset;
            Art.UsePicture();
            for (int P = 0; P < ListPaint.Count; ++P)
            {
                float SwatchLeft = PaletteLeft + (P % SwatchesPerRow) * SwatchSize;
                float SwatchTop = Top + (P / SwatchesPerRow) * SwatchSize;
                RacingPaintSwatch DrawnPaint = ListPaint[P];
                RacingMenuArt.DrawFaces(g, DrawnPaint.sprSheet, DrawnPaint.SwatchSource, SwatchLeft, SwatchTop, SwatchLeft + SwatchSize, SwatchTop + SwatchSize, 0f, PaletteOpacity);
                if (P == SelectedIndex)
                {
                    RacingMenuArt.DrawFaces(g, sprMarkerSheet, MarkerSource, SwatchLeft, SwatchTop, SwatchLeft + SwatchSize, SwatchTop + SwatchSize, 0f, PaletteOpacity);
                }
            }

            DrawButtons(g, Art, ButtonOpacity);
        }

        private static void DrawButtons(CustomSpriteBatch g, RacingMenuArt Art, float Opacity)
        {
            Texture2D sprButtons = Art.sprControllerButtons;
            float IconHeight = RacingMenuButtonHint.PaletteIconHeight;
            Rectangle LeftSource = RacingMenuArt.GetSourceRectangle(sprButtons, 0f, 0.5f, 0.125f, 0.5f);
            Rectangle RightSource = RacingMenuArt.GetSourceRectangle(sprButtons, 0.125f, 0.5f, 0.125f, 0.5f);
            float IconWidth = IconHeight * LeftSource.Width / LeftSource.Height;
            float IconTop = (ButtonTop + ButtonBottom - IconHeight) * 0.5f;

            Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, sprButtons, LeftSource, PaletteLeft - IconWidth, IconTop, PaletteLeft, IconTop + IconHeight, 0f, Opacity);
            RacingMenuArt.DrawFaces(g, sprButtons, RightSource, PaletteRight, IconTop, PaletteRight + IconWidth, IconTop + IconHeight, 0f, Opacity);
        }
    }
}
