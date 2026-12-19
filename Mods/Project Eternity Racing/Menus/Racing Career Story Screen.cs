using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A story screen of the career, one of the original's FI_UI_StoryScreens scenes, over the menus' lit metal background alone.
    /// As it opens, its header picture slides in from the left over 0.83 seconds, then its title and icon fade in; once the header's interpolation
    /// ends, after 1.74 seconds, the story's paragraphs show one page at a time. Each page fades in and stays until confirm, or for its interpolation's
    /// 500 seconds (552 for the first), then stays half a second more and is gone, and the next fades in. The prompt shows 0.8 seconds after a page
    /// starts, pulsing, and fades out on confirm. The last page shows the prompt to continue, then its objective fades in and its reward after it,
    /// and confirm then closes the screen. Confirm is taken 0.1 seconds after the screen opens; before a page shows it ends that page at once,
    /// as the scene's play rate stays raised until a page ends. The intro story marks the intro seen when its last page shows.
    /// A story that opens the credits, the world champion's, plays them as it closes, and they end the career at the title.
    /// </summary>
    public sealed class RacingCareerStoryScreen : GameScreen
    {
        /// <summary>
        /// What closing the screen leads to: back to the menu that opened it, the invitational's story after the intro, the invitational's race,
        /// or the leagues after the invitational's success story.
        /// </summary>
        public enum Closings { ReturnToMenu, OpenInvitationalStory, StartInvitational, OpenLeagues }

        private const string MenuFolder = "Racing/Menus/";
        private const float HeaderTop = 0.06135f * 720f;
        private const float HeaderBottom = 0.41825f * 720f;
        private const float OpeningLength = 1.74151f;
        private const float InputDelay = 0.1f;
        private const float PromptDelay = 0.8f;
        private const float FirstPageLength = 552.07758f;
        private const float PageLength = 500.52533f;
        private const float LastPageLength = 0.52534f;
        private const float PageLeaveLength = 0.51552f;
        private const float PromptPulseLength = 1.48235f;
        private const float LineFadeLength = 0.5021f;
        private const float TitleLeft = -0.00008f * 1280f;
        private const float TitleTop = 0.18056f * 720f;
        private const float TitleRight = 1.00207f * 1280f;
        private const float IconLeft = 0.07032f * 1280f;
        private const float IconTop = 0.37638f * 720f;
        private const float IconRight = 0.30781f * 1280f;
        private const float IconBottom = 0.79861f * 720f;
        private const float BodyLeft = 0.3862f * 1280f;
        private const float BodyTop = 0.41806f * 720f;
        private const float BodyRight = 0.9263f * 1280f;
        private const float ObjectiveLeft = 0.38586f * 1280f;
        private const float ObjectiveTop = 0.70139f * 720f;
        private const float RewardTop = 0.76806f * 720f;
        private const float RewardRight = 0.92031f * 1280f;
        private const float PromptLeft = 0.78456f * 1280f;
        private const float PromptTop = 0.8875f * 720f;
        private const float PromptRight = 0.92175f * 1280f;
        private const float PromptBottom = 0.92479f * 720f;
        private const float TitleTextScale = 1f;
        private const float BodyTextScale = 0.4f;
        private const float ObjectiveTextScale = 0.6f;
        private const float ObjectiveColour = 0.9658f;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerCatalog Catalog;
        private readonly RacingCareerProgress Progress;
        private readonly RacingCareerStory Story;
        private readonly Closings Closing;
        private readonly RacingMenuCurve HeaderSlide;
        private readonly RacingMenuCurve TitleFade;
        private readonly RacingMenuCurve IconFade;
        private readonly RacingMenuCurve IconAlphaFade;
        private readonly RacingMenuCurve PageFadeIn;
        private readonly RacingMenuCurve PromptPulse;
        private readonly RacingMenuCurve PromptFadeOut;
        private readonly RacingMenuCurve LineFadeIn;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private Texture2D sprPicture;
        private Texture2D sprIcon;
        private RacingMenuButtonBar NextPrompt;
        private RacingMenuButtonBar ContinuePrompt;
        private List<List<string>> ListPageLine;
        private List<string> ListRewardLine;
        private float SceneTime;
        private bool HasPageStarted;
        private int PageIndex;
        private float PageTime;
        private bool IsPageLeaving;
        private float PageLeaveTime;
        private bool IsPageSkipped;
        private bool IsPromptLeaving;
        private float PromptLeaveTime;

        public RacingCareerStoryScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, RacingCareerStory Story, Closings Closing)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Catalog = Catalog;
            this.Progress = Progress;
            this.Story = Story;
            this.Closing = Closing;

            HeaderSlide = new RacingMenuCurve().AddUserKey(-0.00202f, -0.5f, 2.9913f).AddKey(0.82671f, 0.5f);
            TitleFade = new RacingMenuCurve().AddKey(0.6745f, 0f).AddKey(1.43564f, 1f);
            IconFade = new RacingMenuCurve().AddKey(0.25181f, 0f).AddKey(1.13751f, 1f);
            IconAlphaFade = new RacingMenuCurve().AddKey(0.25041f, 0f).AddKey(1.14109f, 1f);
            PageFadeIn = new RacingMenuCurve().AddKey(0.03344f, 0f).AddKey(0.49423f, 1f);
            PromptPulse = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.72484f, 1f).AddKey(1.48954f, 0f);
            PromptFadeOut = new RacingMenuCurve().AddKey(-0.72827f, 0f).AddKey(-0.00343f, 1f).AddKey(0.23809f, 0f);
            LineFadeIn = new RacingMenuCurve().AddKey(0f, 0f).AddKey(LineFadeLength, 1f);

            SceneTime = 0f;
            HasPageStarted = false;
            PageIndex = 0;
            PageTime = 0f;
            IsPageLeaving = false;
            PageLeaveTime = 0f;
            IsPageSkipped = false;
            IsPromptLeaving = false;
            PromptLeaveTime = 0f;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
            sprPicture = Content.Load<Texture2D>(MenuFolder + Story.PictureName);
            sprIcon = Content.Load<Texture2D>(MenuFolder + Story.IconName);

            float BodyHeight = BodyTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            ListPageLine = new List<List<string>>();
            foreach (string PageText in Story.ListBody)
            {
                ListPageLine.Add(RaceHudLayout.GetListWrappedLine(Art.RegularFont, PageText, BodyHeight, BodyRight - BodyLeft));
            }

            ListRewardLine = RaceHudLayout.GetListWrappedLine(Art.RegularFont, Story.Reward, BodyHeight, RewardRight - ObjectiveLeft);
            NextPrompt = CreatePrompt("Next");
            ContinuePrompt = CreatePrompt("Continue");
        }

        /// <summary>
        /// The prompt's Text label, the A button and its label, aligned right in its box.
        /// </summary>
        private static RacingMenuButtonBar CreatePrompt(string PromptLabel)
        {
            List<RacingMenuButtonHint> ListPromptHint = new List<RacingMenuButtonHint>();
            ListPromptHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, PromptLabel));
            return new RacingMenuButtonBar(ListPromptHint, PromptLeft, PromptTop, PromptRight, PromptBottom, false);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            SceneTime += DeltaTime;
            if (IsPromptLeaving)
            {
                PromptLeaveTime += DeltaTime;
            }

            if (!HasPageStarted && SceneTime >= OpeningLength)
            {
                StartPage(0);
            }
            else if (HasPageStarted)
            {
                UpdatePage(DeltaTime);
            }

            if (SceneTime >= InputDelay && InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                ConfirmPage();
            }
        }

        private void StartPage(int NewPageIndex)
        {
            HasPageStarted = true;
            PageIndex = NewPageIndex;
            PageTime = 0f;
            IsPageLeaving = false;
            IsPromptLeaving = false;
            if (IsLastPage() && Closing == Closings.OpenInvitationalStory)
            {
                Progress.HasSeenIntro = true;
                Progress.SaveProgress();
            }
        }

        private void UpdatePage(float DeltaTime)
        {
            if (IsPageLeaving)
            {
                PageLeaveTime += DeltaTime;
                if (PageLeaveTime >= PageLeaveLength)
                {
                    StartPage(PageIndex + 1);
                }

                return;
            }

            PageTime += DeltaTime;
            if (IsLastPage())
            {
                return;
            }

            float HoldLength = PageLength;
            if (PageIndex == 0)
            {
                HoldLength = FirstPageLength;
            }

            if (IsPageSkipped || PageTime >= HoldLength)
            {
                IsPageSkipped = false;
                IsPageLeaving = true;
                PageLeaveTime = 0f;
            }
        }

        /// <summary>
        /// Fades the prompt out, then closes the screen once the last page shows, or else ends the page at once, the next page included when none shows yet.
        /// </summary>
        private void ConfirmPage()
        {
            IsPromptLeaving = true;
            PromptLeaveTime = 0f;
            if (HasPageStarted && IsLastPage())
            {
                CloseStory();
            }
            else
            {
                IsPageSkipped = true;
            }
        }

        private void CloseStory()
        {
            Sounds.PlaySceneClosed();
            RemoveScreen(this);
            if (Story.OpensCredits)
            {
                PushScreen(new RacingCreditsScreen(Sounds, Art, true));
                return;
            }

            switch (Closing)
            {
                case Closings.OpenInvitationalStory:
                    Sounds.PlaySceneOpened();
                    PushScreen(new RacingCareerStoryScreen(Sounds, Art, Catalog, Progress, Catalog.DicStoryByKey[Catalog.InvitationalStoryKey], Closings.StartInvitational));
                    break;

                case Closings.StartInvitational:
                    RacingCareerSeriesRun InvitationalRun = new RacingCareerSeriesRun(Catalog, Progress, Catalog.DicSeriesByKey[Catalog.InvitationalSeriesKey], Catalog.InvitationalDifficulty,
                        RacingCareerSeriesPlayer.GetSoloPlayers());

                    InvitationalRun.HasStarted = true;
                    PushScreen(new RacingLoadingScreen(new RacingMap(InvitationalRun, Sounds, Art)));
                    break;

                case Closings.OpenLeagues:
                    Sounds.PlaySceneOpened();
                    PushScreen(new RacingCareerLeagueScreen(Sounds, Art, Catalog, Progress));
                    break;
            }
        }

        private bool IsLastPage()
        {
            return PageIndex == ListPageLine.Count - 1;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.DrawBackground(g);

            float HeaderCentre = HeaderSlide.GetValue(SceneTime) * 1280f;
            Art.UseStoryHeader();
            RacingMenuArt.DrawFaces(g, sprPicture, new Rectangle(0, 0, sprPicture.Width, sprPicture.Height), HeaderCentre - 640f, HeaderTop, HeaderCentre + 640f, HeaderBottom, 0f, 1f);

            DrawTitle(g, TitleFade.GetValue(SceneTime));

            if (Story.IsIconInBox)
            {
                Art.UsePictureBox();
            }
            else
            {
                Art.UsePicture();
            }

            float IconOpacity = IconFade.GetValue(SceneTime) * IconAlphaFade.GetValue(SceneTime);
            RacingMenuArt.DrawFaces(g, sprIcon, new Rectangle(0, 0, sprIcon.Width, sprIcon.Height), IconLeft, IconTop, IconRight, IconBottom, 0f, IconOpacity);

            if (HasPageStarted)
            {
                DrawPage(g);
                DrawPrompt(g);
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawTitle(CustomSpriteBatch g, float Opacity)
        {
            SpriteFont Font = Art.TitleFont;
            float TextHeight = TitleTextScale * RaceHudLayout.GetCellHeight(Font);
            float TextWidth = RaceHudLayout.GetReferenceTextWidth(Font, Story.Title, TextHeight);
            Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawTopLeftText(g, Font, Story.Title, new Vector2((TitleLeft + TitleRight - TextWidth) / 2f, TitleTop), TextHeight, Color.White * Opacity);
        }

        private void DrawPage(CustomSpriteBatch g)
        {
            float PageOpacity = 1f;
            if (!IsPageLeaving)
            {
                PageOpacity = PageFadeIn.GetValue(PageTime);
                if (IsPageSkipped)
                {
                    PageOpacity = 1f;
                }
            }

            float BodyHeight = BodyTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Art.UseText(RacingMenuTextMaterial.Plain);
            List<string> ListLine = ListPageLine[PageIndex];
            for (int L = 0; L < ListLine.Count; ++L)
            {
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListLine[L], new Vector2(BodyLeft, BodyTop + L * BodyHeight), BodyHeight, Color.White * PageOpacity);
            }

            if (!IsLastPage())
            {
                return;
            }

            float ObjectiveOpacity = LineFadeIn.GetValue(PageTime - LastPageLength);
            float ObjectiveHeight = ObjectiveTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Art.UseText(RacingMenuTextMaterial.GlowPurple);
            Color ObjectiveColor = new Color(ObjectiveColour, ObjectiveColour, ObjectiveColour) * ObjectiveOpacity;
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, Story.Objective, new Vector2(ObjectiveLeft, ObjectiveTop), ObjectiveHeight, ObjectiveColor);

            float RewardOpacity = LineFadeIn.GetValue(PageTime - LastPageLength - LineFadeLength);
            Art.UseText(RacingMenuTextMaterial.Plain);
            for (int L = 0; L < ListRewardLine.Count; ++L)
            {
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListRewardLine[L], new Vector2(ObjectiveLeft, RewardTop + L * BodyHeight), BodyHeight, Color.White * RewardOpacity);
            }
        }

        /// <summary>
        /// The prompt to go to the next page, or to continue on the last page.
        /// </summary>
        private void DrawPrompt(CustomSpriteBatch g)
        {
            float PromptTime = PageTime - PromptDelay;
            if (IsPageLeaving || PromptTime < 0f)
            {
                return;
            }

            float PromptOpacity = PromptPulse.GetValue(PromptTime % PromptPulseLength);
            if (IsPromptLeaving)
            {
                if (PromptLeaveTime >= PromptFadeOut.GetEndTime())
                {
                    return;
                }

                PromptOpacity = PromptFadeOut.GetValue(PromptLeaveTime);
            }

            if (IsLastPage())
            {
                ContinuePrompt.Draw(g, Art, PromptOpacity);
            }
            else
            {
                NextPrompt.Draw(g, Art, PromptOpacity);
            }
        }
    }
}
