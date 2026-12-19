using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A scene's Buttons label, docked in the frame's button region: its markup's button icons and texts on one line, aligned right and centered
    /// up and down, or in a region of its own, centered both ways, as the pause options place theirs, with the skin's FILabelArial12, regular_wide at 0.4 of its cells' height without a material. An icon is twice as high as the text,
    /// centred on it, as an inline image of the original's strings, and the hints are apart by a space, as the scenes' markup writes them.
    /// </summary>
    public class RacingMenuButtonBar
    {
        private const float TextScale = 0.4f;
        private const string HintSeparator = " ";

        private readonly List<RacingMenuButtonHint> ListButtonHint;
        /// <summary>
        /// The region's faces on the 1280 by 720 screen.
        /// </summary>
        private readonly float Left;
        private readonly float Top;
        private readonly float Right;
        private readonly float Bottom;
        private readonly bool IsCentered;

        /// <summary>
        /// The hints aligned right in the frame's button region.
        /// </summary>
        public RacingMenuButtonBar(List<RacingMenuButtonHint> ListButtonHint)
            : this(ListButtonHint, 120f, 624f, 1168f, 688f, false)
        {
        }

        public RacingMenuButtonBar(List<RacingMenuButtonHint> ListButtonHint, float Left, float Top, float Right, float Bottom, bool IsCentered)
        {
            this.ListButtonHint = ListButtonHint;
            this.Left = Left;
            this.Top = Top;
            this.Right = Right;
            this.Bottom = Bottom;
            this.IsCentered = IsCentered;
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, float Opacity)
        {
            SpriteFont Font = Art.RegularFont;
            Texture2D sprButtons = Art.sprControllerButtons;
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Font);
            float IconHeight = RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
            float SeparatorWidth = RaceHudLayout.GetReferenceTextWidth(Font, HintSeparator, TextHeight);
            float LineWidth = 0f;
            for (int H = 0; H < ListButtonHint.Count; ++H)
            {
                RacingMenuButtonHint WidthHint = ListButtonHint[H];
                Rectangle IconSource = GetIconSource(sprButtons, WidthHint);
                LineWidth += IconHeight * IconSource.Width / IconSource.Height + RaceHudLayout.GetReferenceTextWidth(Font, WidthHint.Label, TextHeight);
                if (H > 0)
                {
                    LineWidth += SeparatorWidth;
                }
            }

            float DrawX = Right - LineWidth;
            if (IsCentered)
            {
                DrawX = (Left + Right - LineWidth) / 2f;
            }

            float LineTop = (Top + Bottom - TextHeight) / 2f;
            float IconTop = (Top + Bottom - IconHeight) / 2f;
            for (int H = 0; H < ListButtonHint.Count; ++H)
            {
                RacingMenuButtonHint DrawnHint = ListButtonHint[H];
                if (H > 0)
                {
                    DrawX += SeparatorWidth;
                }

                Rectangle IconSource = GetIconSource(sprButtons, DrawnHint);
                float IconWidth = IconHeight * IconSource.Width / IconSource.Height;
                Art.UseButton(Vector3.Zero);
                RacingMenuArt.DrawFaces(g, sprButtons, IconSource, DrawX, IconTop, DrawX + IconWidth, IconTop + IconHeight, 0f, Opacity);
                DrawX += IconWidth;

                Art.UseText(RacingMenuTextMaterial.Plain);
                RaceHudLayout.DrawTopLeftText(g, Font, DrawnHint.Label, new Vector2(DrawX, LineTop), TextHeight, Color.White * Opacity);
                DrawX += RaceHudLayout.GetReferenceTextWidth(Font, DrawnHint.Label, TextHeight);
            }
        }

        private static Rectangle GetIconSource(Texture2D sprButtons, RacingMenuButtonHint ActiveHint)
        {
            Vector4 Coordinates = ActiveHint.IconCoordinates;
            return RacingMenuArt.GetSourceRectangle(sprButtons, Coordinates.X, Coordinates.Y, Coordinates.Z, Coordinates.W);
        }
    }
}
