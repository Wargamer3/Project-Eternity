using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core
{
    public class TextWrapCache
    {
        private SpriteFont WrappedFont;
        private string WrappedText;
        private int WrappedWidth;
        private List<string> ListWrappedLine;

        public TextWrapCache()
        {
            ListWrappedLine = new List<string>();
        }

        public List<string> WrapToWidth(SpriteFont TextFont, string Text, int TextMaxWidthInPixel)
        {
            if (TextFont != WrappedFont || Text != WrappedText || TextMaxWidthInPixel != WrappedWidth)
            {
                WrappedFont = TextFont;
                WrappedText = Text;
                WrappedWidth = TextMaxWidthInPixel;
                ListWrappedLine = TextHelper.FitToWidth(TextFont, Text, TextMaxWidthInPixel);
            }

            return ListWrappedLine;
        }
    }
}
