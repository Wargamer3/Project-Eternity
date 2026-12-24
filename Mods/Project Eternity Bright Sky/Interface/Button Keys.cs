using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The keys that stand for the pad's buttons the floors' messages name: as glyphs of the gaiji picture (FconvCodeTbl) in the message files, as tags in the
    /// scripts' own lines.
    /// </summary>
    public static class ButtonKeys
    {
        private const string ConfirmKey = "X";
        private const string LockKey = "F";
        private const string MenuKey = "W";
        private const string LeftShoulderKey = "D";
        private const string RightShoulderKey = "C";
        private const int LeftShoulderCode = 0xFD02;
        private const int RightShoulderCode = 0xFD03;
        private const int ConfirmCode = 0xFD06;
        private const int MenuCode = 0xFD09;

        private static readonly Dictionary<int, string> DicKeyByCode = new Dictionary<int, string>()
        {
            { LeftShoulderCode, LeftShoulderKey }, { RightShoulderCode, RightShoulderKey }, { ConfirmCode, ConfirmKey }, { MenuCode, MenuKey }
        };

        /// <summary>
        /// The tags and what is written for them: the arrows stand for the stick without its name.
        /// </summary>
        private static readonly string[] ArrayTag = { "(O)", "(X)", "[l1]", "[r1]", "(L) ", "(L)" };
        private static readonly string[] ArrayTagText = { ConfirmKey, LockKey, LeftShoulderKey, RightShoulderKey, string.Empty, string.Empty };

        /// <summary>
        /// The key of a glyph's button, or the empty text for the other glyphs.
        /// </summary>
        public static string GetKey(int GlyphCode)
        {
            string Key;
            if (DicKeyByCode.TryGetValue(GlyphCode, out Key))
            {
                return Key;
            }

            return string.Empty;
        }

        public static string ReplaceTags(string Text)
        {
            for (int T = 0; T < ArrayTag.Length; ++T)
            {
                Text = Text.Replace(ArrayTag[T], ArrayTagText[T]);
            }

            return Text;
        }
    }
}
