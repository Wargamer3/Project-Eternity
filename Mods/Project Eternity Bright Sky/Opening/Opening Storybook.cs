using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The storybook a new game opens on (OPENING_BOOK in game/battle_globals.cpp): the open book out of the black, then its twelve pages, each
    /// read until Cross. The last one gone, the book stays behind the name board. Start leaves it at once, which the game does not have.
    /// </summary>
    public class OpeningStorybook
    {
        public enum Steps { FadeIn, TextIn, Wait, TextOut, Finish, Done }

        public const int PageCount = 12;
        private const int FirstPageMessage = 100;
        private const int TextFadeStep = 2;
        private const int TextRows = 3;
        private const int TextMiddle = 0x14C;
        private const int TextTop = 316;
        private const int ArrowBlinkShift = 4;
        private const int FinishFadeStep = 1;
        private const int SkipFadeStep = 8;
        private const int HintRight = 610;
        private const int HintY = 418;
        private const int StartIconCode = -0x2FF;
        private const string HintText = " Skip";
        private const int LetterWidth = 12;
        private const int LetterHeight = 20;
        private static readonly GaijiTextStyle PageStyle = new GaijiTextStyle(LetterWidth, LetterHeight, false, false, GaijiTextStyle.Edges.Table, GaijiFont.White);

        private readonly byte[] ArrayMessageFile;
        private readonly string[] ArrayCharacterName;
        private OpeningText PageText;
        private int TextPage;
        private int Clock;
        private bool IsSkipped;

        public Steps ActiveStep;
        public int Page;

        /// <summary>
        /// How dark the black over the book is and how full its text, 128 whole.
        /// </summary>
        public int Cover;
        public int TextAlpha;

        public OpeningStorybook(byte[] ArrayMessageFile, string[] ArrayCharacterName)
        {
            this.ArrayMessageFile = ArrayMessageFile;
            this.ArrayCharacterName = ArrayCharacterName;
            PageText = null;
            TextPage = -1;
            Clock = 0;
            IsSkipped = false;
            ActiveStep = Steps.FadeIn;
            Page = 0;
            Cover = BrightSkyInterface.FullIntensity;
            TextAlpha = 0;
        }

        /// <summary>
        /// The pages left are not read.
        /// </summary>
        public void Skip()
        {
            if (ActiveStep != Steps.Done)
            {
                IsSkipped = true;
                ActiveStep = Steps.Finish;
            }
        }

        /// <summary>
        /// OpeningBookKey, a tick.
        /// </summary>
        public void Step(bool IsConfirm)
        {
            ++Clock;
            switch (ActiveStep)
            {
                case Steps.FadeIn:
                    Cover = Math.Max(Cover - 1, 0);
                    if (Cover == 0)
                    {
                        ActiveStep = Steps.TextIn;
                    }
                    break;

                case Steps.TextIn:
                    TextAlpha += TextFadeStep;
                    if (TextAlpha >= BrightSkyInterface.FullIntensity)
                    {
                        TextAlpha = BrightSkyInterface.FullIntensity;
                        ActiveStep = Steps.Wait;
                    }
                    break;

                case Steps.Wait:
                    if (IsConfirm)
                    {
                        ActiveStep = Steps.TextOut;
                        if (Page >= PageCount - 1)
                        {
                            ActiveStep = Steps.Finish;
                        }
                    }
                    break;

                case Steps.TextOut:
                    TextAlpha -= TextFadeStep;
                    if (TextAlpha <= 0)
                    {
                        TextAlpha = 0;
                        ++Page;
                        ActiveStep = Steps.TextIn;
                    }
                    break;

                case Steps.Finish:
                    int FadeStep = FinishFadeStep;
                    if (IsSkipped)
                    {
                        FadeStep = SkipFadeStep;
                    }

                    TextAlpha = Math.Max(TextAlpha - FadeStep, 0);
                    Cover = Math.Max(Cover - FadeStep, 0);
                    if (TextAlpha == 0 && Cover == 0)
                    {
                        ActiveStep = Steps.Done;
                    }
                    break;
            }
        }

        /// <summary>
        /// OpeningBookDraw: the book over the whole frame, the page's text at its foot.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D BookSheet)
        {
            if (BookSheet != null)
            {
                Rectangle Frame = new Rectangle(0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight);
                Interface.DrawStretchedSprite(g, BookSheet, Frame, 0, 0, BookSheet.Width, BookSheet.Height, Color.White);
            }

            if (ActiveStep != Steps.Done && TextAlpha > 0)
            {
                if (TextPage != Page)
                {
                    TextPage = Page;
                    PageText = new OpeningText(Interface, ArrayMessageFile, FirstPageMessage + Page, ArrayCharacterName, PageStyle);
                }

                int X = TextMiddle - LetterWidth - (PageText.Width >> 1);
                int Y = OpeningMessage.ToScreenY(TextTop);
                PageText.Draw(g, Interface, X, Y, TextRows, TextAlpha);
                if (((Clock >> ArrowBlinkShift) & 1) != 0)
                {
                    PageText.DrawPageArrow(g, Interface, X, Y, TextRows, TextAlpha);
                }
            }

            if (!IsSkipped && ActiveStep != Steps.Finish && ActiveStep != Steps.Done)
            {
                string Hint = GaijiFont.GetIconLetter(StartIconCode) + HintText;
                Interface.DrawText(g, Hint, HintRight - Interface.Font.MeasureWidth(Hint, PageStyle), HintY, PageStyle, BrightSkyInterface.FullIntensity);
            }

            if (Cover > 0)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, Cover));
            }
        }
    }
}
