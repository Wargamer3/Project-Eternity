namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the event script's 16 sprites (ED_SPRITE): a part of a sheet the script loaded (_SP_SET_TEX), drawn over the screen at its own
    /// size or stretched (_SP_SET_POS) while its layer is not 0 (_SP_DRAW). EdEventSpriteDraw draws them in their order, after the screen
    /// filter and before the event battle and the message windows, such as the pictures of the Divine Beast Cave's fourth floor.
    /// </summary>
    public class DungeonEventSprite
    {
        public const int SpriteCount = 16;

        /// <summary>
        /// A width or height of -1 draws the sheet's part at its own size.
        /// </summary>
        public const int OwnSize = -1;

        /// <summary>
        /// CSpriteTable::AddTable: a picture as high as the television's 448 lines covers the 480 of the 2D screen.
        /// </summary>
        private const int FullPictureHeight = 448;
        private const int FullScreenHeight = 480;

        /// <summary>
        /// InitSprite: red, green, blue and alpha at 128, the colours as they are.
        /// </summary>
        public const int NeutralColor = 128;

        public bool IsEnabled;
        public string SheetName;
        public int SourceX;
        public int SourceY;
        public int SourceWidth;
        public int SourceHeight;
        public bool IsBilinear;
        public float X;
        public float Y;
        public int Width;
        public int Height;
        public int Layer;
        public int Red;
        public int Green;
        public int Blue;
        public int Alpha;

        /// <summary>
        /// move_x and move_y (_SP_SET_MOVE): how far the sprite drifts each drawn frame, as the ending's staff roll climbs.
        /// </summary>
        public float MoveX;
        public float MoveY;

        public DungeonEventSprite()
        {
            Clear();
        }

        /// <summary>
        /// InitSprite (_SP_INIT): no sheet, hidden, at its own size, its colours as they are.
        /// </summary>
        public void Clear()
        {
            IsEnabled = false;
            SheetName = string.Empty;
            SourceX = 0;
            SourceY = 0;
            SourceWidth = 0;
            SourceHeight = 0;
            IsBilinear = false;
            X = 0f;
            Y = 0f;
            Width = OwnSize;
            Height = OwnSize;
            Layer = 0;
            Red = NeutralColor;
            Green = NeutralColor;
            Blue = NeutralColor;
            Alpha = NeutralColor;
            MoveX = 0f;
            MoveY = 0f;
        }

        /// <summary>
        /// A sprite of the tables (_DRAW_SPRITE, _DRAW_BG_SPRITE): at its sheet part's size, unless that is a full picture.
        /// </summary>
        public void SetTableSize()
        {
            Width = OwnSize;
            Height = OwnSize;
            if (SourceHeight == FullPictureHeight)
            {
                Height = FullScreenHeight;
            }
        }

        /// <summary>
        /// EdEventSpriteDraw: a drawn sprite moves by its drift.
        /// </summary>
        public void Drift()
        {
            if (IsShown)
            {
                X += MoveX;
                Y += MoveY;
            }
        }

        /// <summary>
        /// Whether EdEventSpriteDraw draws it: it has a sheet and a layer.
        /// </summary>
        public bool IsShown
        {
            get
            {
                return IsEnabled && Layer != 0;
            }
        }

        public int GetDrawWidth()
        {
            if (Width < 0)
            {
                return SourceWidth;
            }

            return Width;
        }

        public int GetDrawHeight()
        {
            if (Height < 0)
            {
                return SourceHeight;
            }

            return Height;
        }
    }
}
