using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A wrapped label whose text has FIButtons markups, such as the loading screen's tips: its words in lines no wider than the label's box, each line
    /// centred and the lines centred in the box, or each line from the box's left and the lines from its top. A markup is the button's icon, twice as high as the text as the original draws a button inline, named by
    /// the command the button does in the player's controller set or by the button's own name. A line with an icon is as high as the icon, its text
    /// and icons centred in it.
    /// </summary>
    public static class RacingMenuButtonText
    {
        public enum Alignments { Centred, TopLeft }

        private const string ButtonMarkupStart = "<FIButtons:";

        public static void Draw(CustomSpriteBatch g, RacingMenuArt Art, string Text, Dictionary<string, string> DicButtonNameByCommand, Rectangle Box, float TextHeight,
            RacingMenuTextMaterial TextMaterial, float Opacity, Alignments Alignment)
        {
            SpriteFont Font = Art.RegularFont;
            float SpaceWidth = GetSpaceWidth(Font, TextHeight);
            List<List<string>> ListLineWords = GetListLineWords(Art, Text, DicButtonNameByCommand, Box.Width, TextHeight, SpaceWidth);

            float TextBlockHeight = 0f;
            foreach (List<string> ListWord in ListLineWords)
            {
                TextBlockHeight += GetLineHeight(ListWord, TextHeight);
            }

            float LineTop = Box.Top;
            if (Alignment == Alignments.Centred)
            {
                LineTop = (Box.Top + Box.Bottom - TextBlockHeight) / 2f;
            }

            foreach (List<string> ListWord in ListLineWords)
            {
                float LineHeight = GetLineHeight(ListWord, TextHeight);
                float PieceLeft = Box.Left;
                if (Alignment == Alignments.Centred)
                {
                    float LineWidth = GetLineWidth(Art, ListWord, DicButtonNameByCommand, TextHeight, SpaceWidth);
                    PieceLeft = (Box.Left + Box.Right - LineWidth) / 2f;
                }
                for (int W = 0; W < ListWord.Count; ++W)
                {
                    if (W > 0)
                    {
                        PieceLeft += SpaceWidth;
                    }

                    foreach (string WordPiece in GetListPiece(ListWord[W]))
                    {
                        PieceLeft += DrawPiece(g, Art, WordPiece, DicButtonNameByCommand, PieceLeft, LineTop, LineHeight, TextHeight, TextMaterial, Opacity);
                    }
                }

                LineTop += LineHeight;
            }
        }

        /// <summary>
        /// How far a space puts the next word from the end of the one before, as in a string drawn whole: the space and the font's kerning after
        /// the word's last glyph and after the space itself.
        /// </summary>
        private static float GetSpaceWidth(SpriteFont Font, float TextHeight)
        {
            return RaceHudLayout.GetReferenceTextWidth(Font, "x x", TextHeight) - 2f * RaceHudLayout.GetReferenceTextWidth(Font, "x", TextHeight);
        }

        /// <summary>
        /// Draws the text or the button's icon from its left side, centred in the line, and gives its width.
        /// </summary>
        private static float DrawPiece(CustomSpriteBatch g, RacingMenuArt Art, string WordPiece, Dictionary<string, string> DicButtonNameByCommand, float PieceLeft, float LineTop,
            float LineHeight, float TextHeight, RacingMenuTextMaterial TextMaterial, float Opacity)
        {
            if (!WordPiece.StartsWith(ButtonMarkupStart))
            {
                Art.UseText(TextMaterial);
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, WordPiece, new Vector2(PieceLeft, LineTop + (LineHeight - TextHeight) / 2f), TextHeight, Color.White * Opacity);
                return RaceHudLayout.GetReferenceTextWidth(Art.RegularFont, WordPiece, TextHeight);
            }

            Rectangle IconSource = GetIconSource(Art, WordPiece, DicButtonNameByCommand);
            float IconHeight = RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
            float IconWidth = IconHeight * IconSource.Width / IconSource.Height;
            float IconTop = LineTop + (LineHeight - IconHeight) / 2f;
            Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, Art.sprControllerButtons, IconSource, PieceLeft, IconTop, PieceLeft + IconWidth, IconTop + IconHeight, 0f, Opacity);
            return IconWidth;
        }

        /// <summary>
        /// The words of each line, as many as fit the box's width; a word wider than the box stays alone on its line.
        /// </summary>
        private static List<List<string>> GetListLineWords(RacingMenuArt Art, string Text, Dictionary<string, string> DicButtonNameByCommand, float BoxWidth, float TextHeight,
            float SpaceWidth)
        {
            List<List<string>> ListLineWords = new List<List<string>>();
            List<string> ListWord = new List<string>();
            float LineWidth = 0f;
            foreach (string Word in Text.Split(' '))
            {
                if (Word.Length == 0)
                {
                    continue;
                }

                float WordWidth = GetWordWidth(Art, Word, DicButtonNameByCommand, TextHeight);
                if (ListWord.Count > 0 && LineWidth + SpaceWidth + WordWidth > BoxWidth)
                {
                    ListLineWords.Add(ListWord);
                    ListWord = new List<string>();
                    LineWidth = 0f;
                }

                if (ListWord.Count > 0)
                {
                    LineWidth += SpaceWidth;
                }

                ListWord.Add(Word);
                LineWidth += WordWidth;
            }

            ListLineWords.Add(ListWord);
            return ListLineWords;
        }

        private static float GetLineWidth(RacingMenuArt Art, List<string> ListWord, Dictionary<string, string> DicButtonNameByCommand, float TextHeight, float SpaceWidth)
        {
            float LineWidth = 0f;
            for (int W = 0; W < ListWord.Count; ++W)
            {
                if (W > 0)
                {
                    LineWidth += SpaceWidth;
                }

                LineWidth += GetWordWidth(Art, ListWord[W], DicButtonNameByCommand, TextHeight);
            }

            return LineWidth;
        }

        private static float GetLineHeight(List<string> ListWord, float TextHeight)
        {
            foreach (string Word in ListWord)
            {
                if (Word.Contains(ButtonMarkupStart))
                {
                    return RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
                }
            }

            return TextHeight;
        }

        private static float GetWordWidth(RacingMenuArt Art, string Word, Dictionary<string, string> DicButtonNameByCommand, float TextHeight)
        {
            float WordWidth = 0f;
            foreach (string WordPiece in GetListPiece(Word))
            {
                if (WordPiece.StartsWith(ButtonMarkupStart))
                {
                    Rectangle IconSource = GetIconSource(Art, WordPiece, DicButtonNameByCommand);
                    WordWidth += RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight * IconSource.Width / IconSource.Height;
                }
                else
                {
                    WordWidth += RaceHudLayout.GetReferenceTextWidth(Art.RegularFont, WordPiece, TextHeight);
                }
            }

            return WordWidth;
        }

        /// <summary>
        /// The word cut into its texts and its markups, in order.
        /// </summary>
        private static List<string> GetListPiece(string Word)
        {
            List<string> ListPiece = new List<string>();
            int PieceStart = 0;
            while (PieceStart < Word.Length)
            {
                int MarkupStart = Word.IndexOf(ButtonMarkupStart, PieceStart);
                if (MarkupStart < 0)
                {
                    ListPiece.Add(Word.Substring(PieceStart));
                    PieceStart = Word.Length;
                }
                else
                {
                    if (MarkupStart > PieceStart)
                    {
                        ListPiece.Add(Word.Substring(PieceStart, MarkupStart - PieceStart));
                    }

                    int MarkupEnd = Word.IndexOf('>', MarkupStart);
                    ListPiece.Add(Word.Substring(MarkupStart, MarkupEnd + 1 - MarkupStart));
                    PieceStart = MarkupEnd + 1;
                }
            }

            return ListPiece;
        }

        /// <summary>
        /// The part of the controller buttons picture of the markup's button: the one that does its command in the controller set, or the one it names.
        /// </summary>
        private static Rectangle GetIconSource(RacingMenuArt Art, string ButtonMarkup, Dictionary<string, string> DicButtonNameByCommand)
        {
            string MarkupName = ButtonMarkup.Substring(ButtonMarkupStart.Length, ButtonMarkup.Length - ButtonMarkupStart.Length - 1);
            string ButtonName = MarkupName;
            if (DicButtonNameByCommand.ContainsKey(MarkupName))
            {
                ButtonName = DicButtonNameByCommand[MarkupName];
            }

            Vector4 IconCoordinates = RacingMenuButtonHint.GetButtonCoordinates(ButtonName);
            return RacingMenuArt.GetSourceRectangle(Art.sprControllerButtons, IconCoordinates.X, IconCoordinates.Y, IconCoordinates.Z, IconCoordinates.W);
        }
    }
}
