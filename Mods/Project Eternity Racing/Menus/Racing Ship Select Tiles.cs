using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A row of tiles, the original's VehicleSelect drawn as FIUIVehicleSelectPresenter does, and its DecalSelect: at most seven tiles, and no more
    /// than the list's width holds, each a cell of TileExtents' 128 pixels every 105 pixels, the row centred on the list less 3 pixels a tile and
    /// 20 more, each cell in the middle of the list's height. Each tile is its craft's thumbnail in ShipThumb_Mat, or its emblem in DecalBox_Mike_Mat,
    /// the selected one lit by m_SelectedColor. With more pictures than tiles, arrows of 35 pixels beside the list scroll it, faded where it cannot
    /// scroll. Left and right move the selection and wrap round, as LISTWRAP_Jump. The craft selection's list is 0.24687, 0.69583 to 0.83594, 0.87361
    /// of the screen.
    /// </summary>
    public class RacingShipSelectTiles
    {
        private const int MaxDisplayedShips = 7;
        private const float TileExtent = 105f;
        private const float CellSize = 128f;
        private const float TileWidthLoss = 3f;
        private const float RowPadding = 20f;
        private const float ArrowSize = 35f;
        private const float FadedArrowOpacity = 0.2f;

        private static readonly Vector3 SelectedColour = new Vector3(0.25f, 0.1f, 0.9f);
        private static readonly Vector3 ArrowColour = new Vector3(0.5f, 0f, 1f);
        private static readonly Vector4 LeftArrowCoordinates = new Vector4(0.25f, 0f, 0.125f, 0.5f);
        private static readonly Vector4 RightArrowCoordinates = new Vector4(0.125f, 0f, 0.125f, 0.5f);

        private readonly float ListLeft;
        private readonly float ListTop;
        private readonly float ListRight;
        private readonly float ListBottom;
        private readonly bool AreEmblems;
        private readonly int MaxDisplayedTiles;
        private readonly List<RacingShipThumbnail> ListThumbnail;
        private readonly List<Texture2D> ListEmblem;
        private int TopIndex;

        public int SelectedIndex { get; private set; }

        /// <summary>
        /// The list's faces are shares of the screen.
        /// </summary>
        public RacingShipSelectTiles(float ListLeftShare, float ListTopShare, float ListRightShare, float ListBottomShare, bool AreEmblems)
        {
            ListLeft = ListLeftShare * RacingMenuArt.ReferenceWidth;
            ListTop = ListTopShare * RacingMenuArt.ReferenceHeight;
            ListRight = ListRightShare * RacingMenuArt.ReferenceWidth;
            ListBottom = ListBottomShare * RacingMenuArt.ReferenceHeight;
            this.AreEmblems = AreEmblems;
            MaxDisplayedTiles = MathHelper.Min(MaxDisplayedShips, (int)((ListRight - ListLeft) / TileExtent));
            ListThumbnail = new List<RacingShipThumbnail>();
            ListEmblem = new List<Texture2D>();
            TopIndex = 0;
            SelectedIndex = 0;
        }

        public void SetThumbnails(List<RacingShipThumbnail> ListNewThumbnail, int NewSelectedIndex)
        {
            ListThumbnail.Clear();
            ListThumbnail.AddRange(ListNewThumbnail);
            SelectedIndex = NewSelectedIndex;
            TopIndex = 0;
            KeepSelectionShown();
        }

        /// <summary>
        /// Changes one craft's thumbnail, as a repaint does.
        /// </summary>
        public void SetThumbnail(int TileIndex, RacingShipThumbnail NewThumbnail)
        {
            ListThumbnail[TileIndex] = NewThumbnail;
        }

        public void SetEmblems(List<Texture2D> ListNewEmblem, int NewSelectedIndex)
        {
            ListEmblem.Clear();
            ListEmblem.AddRange(ListNewEmblem);
            SelectedIndex = NewSelectedIndex;
            TopIndex = 0;
            KeepSelectionShown();
        }

        private int GetTileCount()
        {
            if (AreEmblems)
            {
                return ListEmblem.Count;
            }

            return ListThumbnail.Count;
        }

        /// <summary>
        /// Moves the selection by left and right, and gives the direction, 0 when it did not move.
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

            int TileCount = GetTileCount();
            if (Direction == 0 || TileCount < 2)
            {
                return 0;
            }

            SelectedIndex = (SelectedIndex + Direction + TileCount) % TileCount;
            KeepSelectionShown();
            return Direction;
        }

        private void KeepSelectionShown()
        {
            if (SelectedIndex < TopIndex)
            {
                TopIndex = SelectedIndex;
            }
            else if (SelectedIndex >= TopIndex + MaxDisplayedTiles)
            {
                TopIndex = SelectedIndex - MaxDisplayedTiles + 1;
            }
        }

        /// <summary>
        /// Draws the arrows and the tiles, moved down by the offset of the original's Switch matinee.
        /// </summary>
        public void Draw(CustomSpriteBatch g, RacingMenuArt Art, float Opacity, float VerticalOffset)
        {
            float Top = ListTop + VerticalOffset;
            int TileCount = GetTileCount();
            if (TileCount > MaxDisplayedTiles)
            {
                DrawArrows(g, Art, Opacity, Top, TileCount);
            }

            int ShownCount = TileCount;
            if (ShownCount > MaxDisplayedTiles)
            {
                ShownCount = MaxDisplayedTiles;
            }

            float RowLeft = (ListLeft + ListRight) * 0.5f - (ShownCount * (TileExtent - TileWidthLoss) * 0.5f + RowPadding);
            float CellTop = Top + (ListBottom - ListTop - CellSize) * 0.5f;
            for (int T = TopIndex; T < TopIndex + MaxDisplayedTiles && T < TileCount; ++T)
            {
                Vector3 TileColour = Vector3.Zero;
                if (T == SelectedIndex)
                {
                    TileColour = SelectedColour;
                }

                float CellLeft = RowLeft + (T - TopIndex) * TileExtent;
                Texture2D sprPicture;
                if (AreEmblems)
                {
                    sprPicture = ListEmblem[T];
                    Art.UseEmblemTile(TileColour);
                }
                else
                {
                    RacingShipThumbnail DrawnThumbnail = ListThumbnail[T];
                    sprPicture = DrawnThumbnail.sprPicture;
                    Art.UseShipTile(TileColour, DrawnThumbnail);
                }

                RacingMenuArt.DrawFaces(g, sprPicture, new Rectangle(0, 0, sprPicture.Width, sprPicture.Height), CellLeft, CellTop, CellLeft + CellSize, CellTop + CellSize, 0f, Opacity);
            }
        }

        private void DrawArrows(CustomSpriteBatch g, RacingMenuArt Art, float Opacity, float Top, int TileCount)
        {
            Texture2D sprIcons = Art.sprButtonIcons;
            Rectangle LeftSource = RacingMenuArt.GetSourceRectangle(sprIcons, LeftArrowCoordinates.X, LeftArrowCoordinates.Y, LeftArrowCoordinates.Z, LeftArrowCoordinates.W);
            Rectangle RightSource = RacingMenuArt.GetSourceRectangle(sprIcons, RightArrowCoordinates.X, RightArrowCoordinates.Y, RightArrowCoordinates.Z, RightArrowCoordinates.W);
            float ArrowTop = Top + (ListBottom - ListTop) * 0.5f - ArrowSize * 0.5f;

            DrawArrow(g, Art, sprIcons, LeftSource, ListLeft - ArrowSize, ArrowTop, TopIndex > 0, Opacity);
            DrawArrow(g, Art, sprIcons, RightSource, ListRight, ArrowTop, TopIndex + MaxDisplayedTiles < TileCount, Opacity);
        }

        private static void DrawArrow(CustomSpriteBatch g, RacingMenuArt Art, Texture2D sprIcons, Rectangle Source, float Left, float Top, bool CanScroll, float Opacity)
        {
            Vector3 DrawnArrowColour = Vector3.Zero;
            float ArrowOpacity = Opacity * FadedArrowOpacity;
            if (CanScroll)
            {
                DrawnArrowColour = ArrowColour;
                ArrowOpacity = Opacity;
            }

            Art.UseButton(DrawnArrowColour);
            RacingMenuArt.DrawFaces(g, sprIcons, Source, Left, Top, Left + ArrowSize, Top + ArrowSize, 0f, ArrowOpacity);
        }
    }
}
