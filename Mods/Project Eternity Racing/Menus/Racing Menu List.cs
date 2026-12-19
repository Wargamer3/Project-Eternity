using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A menu list of the original, its FIUIMenuList drawn by FIUIMenuListPresenter (0x82d35158 in default.xex): rows of the list's row height
    /// from the top of the menu region, each row shifted right by the presenter's cell offset more than the one above, as many as fit in the region.
    /// When there are more entries than rows, an up arrow sits above the list and a down arrow below its last row, both 3 % of the list's width
    /// in from its left and the down arrow shifted with the rows. The entries are written with the skin's FIMenuStyle, regular_wide at half its
    /// cells' height: the current entry with FIMenuStyleSelected's Text_Glow_Purple_Flash, a disabled one with FIMenuStyle's disabled Text_Faded.
    /// Up and down move to the previous or next enabled entry and jump from one end to the other, as LISTWRAP_Jump.
    /// A list without entries, such as a category the career opened nothing of, draws no row and has no current entry, as a UIList without items.
    /// </summary>
    public class RacingMenuList
    {
        private const float RowHeight = 44f;
        private const float CellOffset = 7f;
        private const float TextScale = 0.5f;
        private const float ArrowSize = 35f;
        private const float ArrowLeftShare = 0.03f;

        /// <summary>
        /// Icon_ArrowUp and Icon_ArrowDown, Buttons_Mat instances on the HUD's button icons, purple.
        /// </summary>
        private static readonly Vector4 UpArrowCoordinates = new Vector4(0.25f, 0.5f, 0.125f, 0.5f);
        private static readonly Vector4 DownArrowCoordinates = new Vector4(0.125f, 0.5f, 0.125f, 0.5f);
        private static readonly Vector3 ArrowColour = new Vector3(0.5f, 0f, 1f);

        public readonly List<RacingMenuEntry> ListEntry;
        private readonly float Left;
        private readonly float Top;
        private readonly float Right;
        private readonly int MaxVisibleItems;
        private int TopIndex;
        public int SelectedIndex { get; private set; }

        public RacingMenuEntry SelectedEntry
        {
            get { return ListEntry[SelectedIndex]; }
        }

        public RacingMenuList(List<RacingMenuEntry> ListEntry, Rectangle Region)
        {
            this.ListEntry = ListEntry;
            Left = Region.Left;
            Top = Region.Top;
            Right = Region.Right;
            MaxVisibleItems = (int)(Region.Height / RowHeight);
            TopIndex = 0;
            SelectedIndex = 0;
            if (ListEntry.Count > 0 && !ListEntry[0].IsEnabled)
            {
                SelectedIndex = GetNextEnabledIndex(0, 1);
            }
        }

        public bool HasEntries()
        {
            return ListEntry.Count > 0;
        }

        /// <summary>
        /// Moves the current entry up or down by the player's input. Returns -1 when it moved up, 1 when it moved down and 0 otherwise.
        /// </summary>
        public int UpdateSelection()
        {
            int Direction = 0;
            if (InputHelper.InputUpPressed())
            {
                Direction = -1;
            }
            else if (InputHelper.InputDownPressed())
            {
                Direction = 1;
            }

            if (Direction == 0)
            {
                return 0;
            }

            int NextIndex = GetNextEnabledIndex(SelectedIndex, Direction);
            if (NextIndex == SelectedIndex)
            {
                return 0;
            }

            SelectedIndex = NextIndex;
            if (SelectedIndex < TopIndex)
            {
                TopIndex = SelectedIndex;
            }
            else if (SelectedIndex >= TopIndex + MaxVisibleItems)
            {
                TopIndex = SelectedIndex - MaxVisibleItems + 1;
            }

            return Direction;
        }

        /// <summary>
        /// Makes the entry current and scrolls the list to show it, as a list that opens on the craft's part.
        /// </summary>
        public void SelectEntry(int EntryIndex)
        {
            SelectedIndex = EntryIndex;
            TopIndex = 0;
            if (SelectedIndex >= MaxVisibleItems)
            {
                TopIndex = SelectedIndex - MaxVisibleItems + 1;
            }
        }

        private int GetNextEnabledIndex(int StartIndex, int Direction)
        {
            int EntryIndex = StartIndex;
            for (int E = 0; E < ListEntry.Count; ++E)
            {
                EntryIndex = (EntryIndex + Direction + ListEntry.Count) % ListEntry.Count;
                if (ListEntry[EntryIndex].IsEnabled)
                {
                    return EntryIndex;
                }
            }

            return StartIndex;
        }

        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, float Opacity)
        {
            if (ListEntry.Count > MaxVisibleItems)
            {
                DrawArrows(g, Art, Opacity);
            }

            SpriteFont Font = Art.RegularFont;
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Font);
            for (int E = TopIndex; E < TopIndex + MaxVisibleItems && E < ListEntry.Count; ++E)
            {
                RacingMenuEntry DrawnEntry = ListEntry[E];
                int Row = E - TopIndex;
                Vector2 CellTopLeft = new Vector2(Left + Row * CellOffset, Top + Row * RowHeight);
                Art.UseText(GetTextMaterial(E));
                RaceHudLayout.DrawTopLeftText(g, Font, DrawnEntry.Label, CellTopLeft, TextHeight, Color.White * Opacity);
            }
        }

        private RacingMenuTextMaterial GetTextMaterial(int EntryIndex)
        {
            if (!ListEntry[EntryIndex].IsEnabled)
            {
                return RacingMenuTextMaterial.Faded;
            }

            if (EntryIndex == SelectedIndex)
            {
                return RacingMenuTextMaterial.GlowPurpleFlash;
            }

            return RacingMenuTextMaterial.Plain;
        }

        private void DrawArrows(CustomSpriteBatch g, RacingMenuArt Art, float Opacity)
        {
            float ArrowLeft = Left + (Right - Left) * ArrowLeftShare;
            float DownArrowLeft = ArrowLeft + CellOffset * MaxVisibleItems;
            float DownArrowTop = Top + MaxVisibleItems * RowHeight;
            Texture2D sprIcons = Art.sprButtonIcons;
            Rectangle UpSource = RacingMenuArt.GetSourceRectangle(sprIcons, UpArrowCoordinates.X, UpArrowCoordinates.Y, UpArrowCoordinates.Z, UpArrowCoordinates.W);
            Rectangle DownSource = RacingMenuArt.GetSourceRectangle(sprIcons, DownArrowCoordinates.X, DownArrowCoordinates.Y, DownArrowCoordinates.Z, DownArrowCoordinates.W);

            Art.UseButton(ArrowColour);
            RacingMenuArt.DrawFaces(g, sprIcons, UpSource, ArrowLeft, Top - ArrowSize, ArrowLeft + ArrowSize, Top, 0f, Opacity);
            RacingMenuArt.DrawFaces(g, sprIcons, DownSource, DownArrowLeft, DownArrowTop, DownArrowLeft + ArrowSize, DownArrowTop + ArrowSize, 0f, Opacity);
        }
    }
}
