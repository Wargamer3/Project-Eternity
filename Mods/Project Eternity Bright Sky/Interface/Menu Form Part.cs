using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One part of a menu form (MENUFORMPARTS_TYPE): a picture rectangle named by a TD entry (NRL, NORMAL2), a number of a TD digit row
    /// (NUMBER1, NUMBER2), an item icon (ITEM), a plain box (FILLBOX), a place the code draws at (FUNCINFO), the menu's hand (CURSOR) or a
    /// switch of the picture's palette (PART_DTYPE "clut_reload": the parts after it drawn from the darkened copy, Info 0, or the picture's own,
    /// Info 1), at X, Y from the form.
    /// </summary>
    public class MenuFormPart
    {
        public enum PartKinds { Normal, Normal2, Number1, Number2, Item, FillBox, FuncInfo, Cursor, ClutReload }

        public readonly PartKinds Kind;
        public readonly string TextureName;
        public readonly string Name;
        public readonly int X;
        public readonly int Y;

        /// <summary>
        /// The size drawn, the TD entry's own when the statement gives none (-1); for numbers, the step added to the digit width and the
        /// step down from one digit to the next.
        /// </summary>
        public int Width;
        public int Height;

        /// <summary>
        /// etc_info[0]: a number's alignment (MENU_NUMBER_ALIGN_RIGHT 0, CENTER 1, LEFT 2) or its digit count (NUMBER2); NORMAL2's slant;
        /// the palette a clut_reload part switches to.
        /// </summary>
        public int Info;

        public bool HasShadow;
        public int ShadowOffset;

        /// <summary>
        /// PARTRGBA and FILLBOXINFO: the part's colour on the PS2 scale.
        /// </summary>
        public Color PartColor;

        /// <summary>
        /// PARTVIBER and PARTVIBECNT: how far the part sways across (cosine) and down (sine), and over how many frames for half a swing.
        /// </summary>
        public int SwayX;
        public int SwayY;
        public int SwayFramesX;
        public int SwayFramesY;

        public MenuFormPart(PartKinds Kind, string TextureName, string Name, int X, int Y, int Width, int Height, int Info)
        {
            this.Kind = Kind;
            this.TextureName = TextureName;
            this.Name = Name;
            this.X = X;
            this.Y = Y;
            this.Width = Width;
            this.Height = Height;
            this.Info = Info;
            HasShadow = false;
            ShadowOffset = 0;
            PartColor = new Color(128, 128, 128, 128);
            SwayX = 0;
            SwayY = 0;
            SwayFramesX = 0;
            SwayFramesY = 0;
        }
    }
}
