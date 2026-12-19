using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A choice box of the original, its FIUIChoiceBox drawn by FIUIChoiceBoxPresenter (Render_List 0x82d38d70 in default.xex): the current value
    /// at the box's top left with the skin's FIMenuStyle, regular_wide at half its cells' height, glowing purple and blinking with FIMenuStyleSelected's
    /// Text_Glow_Purple_Flash while the box has the focus. An arrow of 35 pixels sits on each side, outside the box and centred up and down:
    /// Icon_ArrowLeft and Icon_ArrowRight, purple, while the box has the focus, which it can always move as it wraps, and their _Faded instances,
    /// without colour at a fifth of their opacity, otherwise. Left and right move the value and go round from one end to the other, as LISTWRAP_Smooth.
    /// </summary>
    public class RacingMenuChoiceBox
    {
        private const float TextScale = 0.5f;
        private const float ArrowSize = 35f;
        private const float FadedArrowOpacity = 0.2f;

        /// <summary>
        /// The arrows' UVOffset on the HUD's button icons.
        /// </summary>
        private static readonly Vector4 LeftArrowCoordinates = new Vector4(0.25f, 0f, 0.125f, 0.5f);
        private static readonly Vector4 RightArrowCoordinates = new Vector4(0.125f, 0f, 0.125f, 0.5f);
        private static readonly Vector3 ArrowColour = new Vector3(0.5f, 0f, 1f);

        private readonly float Left;
        private readonly float Top;
        private readonly float Right;
        private readonly float Bottom;
        private readonly List<string> ListValue;
        public int SelectedIndex { get; private set; }

        /// <summary>
        /// A box from its faces on the original's 1280 by 720 screen.
        /// </summary>
        public RacingMenuChoiceBox(float Left, float Top, float Right, float Bottom)
        {
            this.Left = Left;
            this.Top = Top;
            this.Right = Right;
            this.Bottom = Bottom;
            ListValue = new List<string>();
            SelectedIndex = 0;
        }

        /// <summary>
        /// Shows other values, as the original gives a box another provider, with the value at the index current, the last one when there are fewer.
        /// </summary>
        public void SetValues(List<string> ListNewValue, int NewSelectedIndex)
        {
            ListValue.Clear();
            ListValue.AddRange(ListNewValue);
            SelectValue(NewSelectedIndex);
        }

        public void SelectValue(int NewSelectedIndex)
        {
            SelectedIndex = MathHelper.Clamp(NewSelectedIndex, 0, ListValue.Count - 1);
        }

        /// <summary>
        /// Moves the current value left or right by the player's input. Returns -1 when it moved left, 1 when it moved right and 0 otherwise.
        /// </summary>
        public int UpdateSelection()
        {
            int Direction = 0;
            if (InputHelper.InputLeftPressed())
            {
                Direction = -1;
            }
            else if (InputHelper.InputRightPressed())
            {
                Direction = 1;
            }

            if (Direction == 0 || ListValue.Count < 2)
            {
                return 0;
            }

            SelectedIndex = (SelectedIndex + Direction + ListValue.Count) % ListValue.Count;
            return Direction;
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, bool HasFocus, float Opacity)
        {
            DrawArrows(g, Art, HasFocus, Opacity);

            RacingMenuTextMaterial ValueMaterial = RacingMenuTextMaterial.Plain;
            if (HasFocus)
            {
                ValueMaterial = RacingMenuTextMaterial.GlowPurpleFlash;
            }

            SpriteFont Font = Art.RegularFont;
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Font);
            Art.UseText(ValueMaterial);
            RaceHudLayout.DrawTopLeftText(g, Font, ListValue[SelectedIndex], new Vector2(Left, Top), TextHeight, Color.White * Opacity);
        }

        private void DrawArrows(CustomSpriteBatch g, RacingMenuArt Art, bool HasFocus, float Opacity)
        {
            Vector3 DrawnArrowColour = Vector3.Zero;
            float ArrowOpacity = Opacity * FadedArrowOpacity;
            if (HasFocus)
            {
                DrawnArrowColour = ArrowColour;
                ArrowOpacity = Opacity;
            }

            Texture2D sprIcons = Art.sprButtonIcons;
            Rectangle LeftSource = RacingMenuArt.GetSourceRectangle(sprIcons, LeftArrowCoordinates.X, LeftArrowCoordinates.Y, LeftArrowCoordinates.Z, LeftArrowCoordinates.W);
            Rectangle RightSource = RacingMenuArt.GetSourceRectangle(sprIcons, RightArrowCoordinates.X, RightArrowCoordinates.Y, RightArrowCoordinates.Z, RightArrowCoordinates.W);
            float ArrowTop = Top + (Bottom - Top - ArrowSize) * 0.5f;

            Art.UseButton(DrawnArrowColour);
            RacingMenuArt.DrawFaces(g, sprIcons, LeftSource, Left - ArrowSize, ArrowTop, Left, ArrowTop + ArrowSize, 0f, ArrowOpacity);
            RacingMenuArt.DrawFaces(g, sprIcons, RightSource, Right, ArrowTop, Right + ArrowSize, ArrowTop + ArrowSize, 0f, ArrowOpacity);
        }
    }
}
