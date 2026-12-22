using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The picture that opens a chapter of the story (_GOTO_DRAW_CHAPTER, MenuChapterInit): its title comes over it, a voice speaks, then the chapter's
    /// music plays to its end.
    /// </summary>
    public class ChapterCard
    {
        private enum CardSteps { None, FadeIn, Shown, FadeOut }

        public const string PictureFolder = "chap";
        private const string BackgroundName = "/chapbg";
        private const string TitleName = "/chaplogo";
        private const string SoundBank = "sp_007";

        /// <summary>
        /// The line spoken over each chapter's picture, from the first chapter.
        /// </summary>
        private static readonly int[] ArrayVoice = { 60600, 2070310, 3060260, 4020120, 5000010, 6000360, 7000010, 8000140 };

        private const int FadeInTicks = 30;
        private const int FadeOutTicks = 60;
        private const float TitleAlphaGain = 3f;
        private const float FullAlpha = 128f;
        private const int ShownTicks = 300;
        private const int SoundTicks = 36;
        private const int SoundEndTicks = 346;
        private const int PictureHeight = 448;
        private const int TitleHeight = 64;
        private const int TitleTop = 44;

        private readonly BrightSky2Interface Interface;
        private readonly ActionSounds Sounds;
        private readonly StoryEventVoice Voice;
        private readonly StoryEventFade Fade;

        private CardSteps CardStep;
        private Texture2D Background;
        private Texture2D Title;
        private float TitleAlpha;
        private int ShownTick;
        private int SilentTick;

        public ChapterCard(BrightSky2Interface Interface, ActionSounds Sounds, StoryEventVoice Voice)
        {
            this.Interface = Interface;
            this.Sounds = Sounds;
            this.Voice = Voice;
            Fade = new StoryEventFade();
            CardStep = CardSteps.None;
            Background = null;
            Title = null;
            TitleAlpha = 0f;
            ShownTick = 0;
            SilentTick = 0;
        }

        public bool IsShown
        {
            get
            {
                return CardStep != CardSteps.None;
            }
        }

        public void Start(IStoryEventStage Stage, int Chapter)
        {
            Background = Stage.LoadEventPicture(PictureFolder + Chapter + BackgroundName);
            Title = Stage.LoadEventPicture(PictureFolder + Chapter + TitleName);
            Voice.Open(ArrayVoice[Chapter]);
            TitleAlpha = 0f;
            ShownTick = 0;
            SilentTick = 0;
            Fade.FadeIn(FadeInTicks, Vector3.Zero);
            CardStep = CardSteps.FadeIn;
        }

        public void Stop()
        {
            CardStep = CardSteps.None;
        }

        public void Step()
        {
            Fade.Step();
            Voice.Step();
            switch (CardStep)
            {
                case CardSteps.FadeIn:
                    if (!Fade.IsEnd)
                    {
                        return;
                    }

                    if (TitleAlpha == 0f)
                    {
                        Voice.Play();
                    }

                    TitleAlpha = Math.Min(FullAlpha, TitleAlpha + TitleAlphaGain);
                    if (TitleAlpha >= FullAlpha)
                    {
                        CardStep = CardSteps.Shown;
                    }

                    return;

                case CardSteps.Shown:
                    ++ShownTick;
                    if (!Voice.IsPlaying)
                    {
                        ++SilentTick;
                    }

                    if (SilentTick == SoundTicks)
                    {
                        Sounds.Play(SoundBank, 0);
                    }

                    if (ShownTick > ShownTicks && SilentTick >= SoundEndTicks)
                    {
                        Fade.FadeOut(FadeOutTicks, Vector3.Zero);
                        CardStep = CardSteps.FadeOut;
                    }

                    return;

                case CardSteps.FadeOut:
                    if (Fade.IsEnd)
                    {
                        CardStep = CardSteps.None;
                    }

                    return;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.Begin(g, false);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.ScreenHeight, Color.Black);
            Interface.DrawStretch(g, Background, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.ScreenHeight, 0, 0, BrightSky2Interface.ScreenWidth,
                PictureHeight, Color.White);
            Interface.DrawRect(g, Title, 0, BrightSky2Interface.ScreenHeight / 2 - TitleTop, BrightSky2Interface.ScreenWidth, TitleHeight, 0, 0,
                Color.White * (TitleAlpha / FullAlpha));
            Interface.DrawRect(g, Title, 0, 0, BrightSky2Interface.ScreenWidth, TitleHeight, 0, TitleHeight, Color.White);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.ScreenHeight, Color.Black * Fade.Opacity);
            g.End();
        }
    }
}
