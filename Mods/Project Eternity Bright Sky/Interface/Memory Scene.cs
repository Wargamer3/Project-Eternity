using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of Dark Heaven Castle's twelve memories of the East King (InitEastKingEvent, EastKingEventKey, EastKingEventDraw), which the Atla
    /// board plays once its picture is whole: a painting over the full screen (eastk/st{n}.pak) and its messages (eastking.bin) one after the
    /// other, over music 22. Cross shows the next message, Circle ends the scene; the music before comes back at the end. The third memory
    /// goes through black to a second painting for its last message.
    /// </summary>
    public class MemoryScene
    {
        private enum Steps { Closed, FadeIn, Message, MessageOut, MessageIn, Closing }

        public const int MemoryCount = 12;

        /// <summary>
        /// The game flag memory N leaves is FirstGameFlag + N (InitEastKingEvent); _EASTKING_COMPLETE wants them all to open the last floor.
        /// </summary>
        public const int FirstGameFlag = 230;
        private const int MemoryMusic = 22;
        private const int FirstMessage = 100;
        private const int MessagesPerMemory = 100;
        private const int TwoPictureMemory = 2;
        private const int SecondPictureMessage = 303;
        private const int FadeTicks = 0x40;
        private const int FadeStep = 2;
        private const int PictureFadeStep = 3;
        private const int MusicFadeOutTicks = 0x5A;
        private const int MusicStopTick = 0x32;
        private const int MusicFadeInTicks = 0x3C;
        private const int TextCenterX = 0x14C - 7;
        private const int TextY = 0x132 * BrightSkyInterface.ScreenHeight / PictureHeight;
        private const int PictureWidth = 640;
        private const int PictureHeight = 448;
        private const int PageArrowSize = 16;
        private const int PageArrowBlinkShift = 4;

        /// <summary>
        /// EastKingMsgMax: the messages of each memory after its first.
        /// </summary>
        private static readonly int[] ArrayNextMessageCount = { 2, 2, 3, 3, 2, 3, 2, 2, 2, 2, 6, 1 };

        private readonly BrightSkyInterface Interface;
        private DungeonMusic Music;
        private byte[] ArrayMemoryMessage;
        private Texture2D PictureSheet;
        private Texture2D SecondPictureSheet;
        private int MemoryNumber;
        private int MessageNumber;
        private int PreviousMusic;
        private Steps Step;
        private int StepCount;
        private int TextAlpha;
        private int BlinkTicks;

        public MemoryScene(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            Music = null;
            ArrayMemoryMessage = null;
            PictureSheet = null;
            SecondPictureSheet = null;
            MemoryNumber = 0;
            MessageNumber = 0;
            PreviousMusic = DungeonMusic.NoMusic;
            Step = Steps.Closed;
            StepCount = 0;
            TextAlpha = 0;
            BlinkTicks = 0;
        }

        /// <summary>
        /// InitEastKingEvent: memory MemoryNumber (its part on the board) starts; PreviousMusic comes back after it.
        /// </summary>
        public void Open(GraphicsDevice Device, int MemoryNumber, byte[] ArrayMemoryMessage, DungeonMusic Music, int PreviousMusic)
        {
            this.MemoryNumber = MemoryNumber;
            this.ArrayMemoryMessage = ArrayMemoryMessage;
            this.Music = Music;
            this.PreviousMusic = PreviousMusic;
            PictureSheet = null;
            SecondPictureSheet = null;
            if (Device != null)
            {
                List<string> ListLoadError = new List<string>();
                PictureSheet = Interface.GetCharacterSheet(Device, GeoramaMenuFiles.GetMemoryTextureName(MemoryNumber, GeoramaMenuFiles.MemoryTextureName), ListLoadError);
                if (MemoryNumber == TwoPictureMemory)
                {
                    SecondPictureSheet = Interface.GetCharacterSheet(Device,
                        GeoramaMenuFiles.GetMemoryTextureName(MemoryNumber, GeoramaMenuFiles.SecondMemoryTextureName), ListLoadError);
                }
            }

            MessageNumber = GetFirstMessage();
            Step = Steps.FadeIn;
            StepCount = 0;
            TextAlpha = 0;
            BlinkTicks = 0;
            PlayMusic(MemoryMusic);
        }

        private int GetFirstMessage()
        {
            return FirstMessage + MessagesPerMemory * MemoryNumber;
        }

        private void PlayMusic(int MusicSet)
        {
            if (Music != null)
            {
                Music.Play(MusicSet);
            }
        }

        /// <summary>
        /// EastKingEventKey, then EastKingMsgDraw's alpha: a tick of the scene. Returns whether it has ended.
        /// </summary>
        public bool Update(int PadBits)
        {
            ++BlinkTicks;
            switch (Step)
            {
                case Steps.Closed:
                    return true;

                case Steps.FadeIn:
                    ++StepCount;
                    if (StepCount > FadeTicks && TextAlpha >= BrightSkyInterface.FullIntensity)
                    {
                        SetStep(Steps.Message);
                    }
                    break;

                case Steps.Message:
                    UpdateMessage(PadBits);
                    break;

                case Steps.MessageOut:
                    ++StepCount;
                    if (TextAlpha <= 0)
                    {
                        ++MessageNumber;
                        SetStep(Steps.MessageIn);
                    }
                    break;

                case Steps.MessageIn:
                    ++StepCount;
                    if (TextAlpha >= BrightSkyInterface.FullIntensity)
                    {
                        SetStep(Steps.Message);
                    }
                    break;

                case Steps.Closing:
                    UpdateClosing();
                    if (Step == Steps.Closed)
                    {
                        return true;
                    }
                    break;
            }

            if (Step == Steps.MessageOut || Step == Steps.Closing)
            {
                TextAlpha = Math.Max(0, TextAlpha - FadeStep);
            }
            else
            {
                TextAlpha = Math.Min(BrightSkyInterface.FullIntensity, TextAlpha + FadeStep);
            }

            return false;
        }

        private void SetStep(Steps NewStep)
        {
            Step = NewStep;
            StepCount = 0;
        }

        private void UpdateMessage(int PadBits)
        {
            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                if (MessageNumber < GetFirstMessage() + ArrayNextMessageCount[MemoryNumber])
                {
                    SetStep(Steps.MessageOut);
                    return;
                }

                SetStep(Steps.Closing);
                if (Music != null)
                {
                    Music.FadeTo(DungeonMusic.NoMusic, MusicFadeOutTicks);
                }
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                SetStep(Steps.Closing);
            }
        }

        private void UpdateClosing()
        {
            if (StepCount == MusicStopTick)
            {
                PlayMusic(DungeonMusic.NoMusic);
            }

            ++StepCount;
            if (StepCount <= FadeTicks)
            {
                return;
            }

            Step = Steps.Closed;
            if (Music != null && PreviousMusic != DungeonMusic.NoMusic)
            {
                Music.Play(PreviousMusic);
                Music.MusicVolume = 0f;
                Music.FadeIn(MusicFadeInTicks);
            }
        }

        /// <summary>
        /// EastKingEventDraw: the painting, the message, and the black the scene starts from, ends in and changes painting through.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Rectangle Screen = new Rectangle(0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight);
            Interface.FillBox(g, 0, 0, Screen.Width, Screen.Height, Color.Black);
            Texture2D ShownSheet = PictureSheet;
            if (MessageNumber == SecondPictureMessage && SecondPictureSheet != null)
            {
                ShownSheet = SecondPictureSheet;
            }

            if (ShownSheet != null)
            {
                g.Draw(ShownSheet, Screen, new Rectangle(0, 0, PictureWidth, PictureHeight), Color.White);
            }

            DrawMessage(g);
            int Fade = Math.Min(Math.Max(GetFade(), 0), BrightSkyInterface.FullIntensity);
            Interface.FillBox(g, 0, 0, Screen.Width, Screen.Height, BrightSkyInterface.GetColor(0, 0, 0, Fade));
        }

        private int GetFade()
        {
            switch (Step)
            {
                case Steps.FadeIn:
                    return BrightSkyInterface.FullIntensity - StepCount * FadeStep;

                case Steps.Closing:
                    return StepCount * FadeStep;

                case Steps.Closed:
                    return BrightSkyInterface.FullIntensity;

                case Steps.MessageOut:
                    if (MessageNumber == SecondPictureMessage - 1)
                    {
                        return StepCount * PictureFadeStep;
                    }
                    break;

                case Steps.MessageIn:
                    if (MessageNumber == SecondPictureMessage)
                    {
                        return BrightSkyInterface.FullIntensity - StepCount * PictureFadeStep;
                    }
                    break;
            }

            return 0;
        }

        /// <summary>
        /// The message's rows, each centred, with the page arrow blinking under them while it waits.
        /// </summary>
        private void DrawMessage(CustomSpriteBatch g)
        {
            if (ArrayMemoryMessage == null || TextAlpha <= 0)
            {
                return;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMemoryMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return;
            }

            DungeonEventMessage Message = new DungeonEventMessage(ArrayCode, string.Empty, new string[0]);
            if (Message.ListPage.Count == 0)
            {
                return;
            }

            GaijiTextStyle Style = GaijiFont.MemoryStyle;
            List<DungeonEventLine> ListLine = Message.ListPage[0];
            for (int L = 0; L < ListLine.Count; ++L)
            {
                int LineWidth = Interface.Font.MeasureWidth(ListLine[L].Text, Style);
                Interface.DrawText(g, ListLine[L].Text, TextCenterX - LineWidth / 2, TextY + L * Style.CharHeight, Style, TextAlpha);
            }

            if (Step == Steps.Message && ((BlinkTicks >> PageArrowBlinkShift) & 1) != 0 && Interface.PageArrowSheet != null)
            {
                Interface.DrawSprite(g, Interface.PageArrowSheet, TextCenterX - PageArrowSize / 2, TextY + ListLine.Count * Style.CharHeight, 0, 0,
                    PageArrowSize, PageArrowSize);
            }
        }
    }
}
