using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The racing title screen, the original's TitleScene: the frame's lit metal background with the title picture half over it, the logo,
    /// PRESS START BUTTON and the credit line. Each time it becomes active it plays its intro, which fades the picture, the button's text
    /// and the credit line in. Confirm plays its leave, which fades them out, then opens the main menu; cancel leaves the racing menus,
    /// which the original's title screen cannot. Left alone for 30 seconds after it first opens, it fades to black and plays the intro movie;
    /// opening the main menu stops that wait for good, as the scene's delay only starts when it is first activated.
    /// The title holds the menus' sounds, at the player's volumes, and starts the menus' music, which the menus above it share. It also loads
    /// the menus' art once for the visit, in its own content, and hands it to the menus above it and to the races they start, which never load
    /// their own: the title stays under them until the player leaves the racing menus.
    /// </summary>
    public sealed class RacingTitleScreen : GameScreen
    {
        private enum Steps { Intro, Leave, AttractFade }

        private const string PressStartText = "PRESS START BUTTON";
        private const float AttractDelay = 30f;
        private const float PressStartTextScale = 0.5f;
        private const float PressStartCentreY = (0.71944f + 0.78611f) / 2f * RacingMenuArt.ReferenceHeight;
        private const float LogoLeft = 0.1f * RacingMenuArt.ReferenceWidth;
        private const float LogoTop = 0.27639f * RacingMenuArt.ReferenceHeight;
        private const float LogoRight = 0.9f * RacingMenuArt.ReferenceWidth;
        /// <summary>
        /// The logo's height is 0.35556 of its owner's, the screen.
        /// </summary>
        private const float LogoBottom = LogoTop + 0.35556f * RacingMenuArt.ReferenceHeight;
        private const float CreditLeft = 0.14845f * RacingMenuArt.ReferenceWidth;
        private const float CreditTop = 0.85278f * RacingMenuArt.ReferenceHeight;
        private const float CreditRight = 0.84843f * RacingMenuArt.ReferenceWidth;
        private const float CreditBottom = 0.93056f * RacingMenuArt.ReferenceHeight;

        private readonly RacingMenuCurve IntroPictureAlphaCurve;
        private readonly RacingMenuCurve IntroPressStartOpacityCurve;
        private readonly RacingMenuCurve IntroPressStartAlphaCurve;
        private readonly RacingMenuCurve IntroCreditOpacityCurve;
        private readonly RacingMenuCurve LeavePictureAlphaCurve;
        private readonly RacingMenuCurve LeaveCreditOpacityCurve;
        private readonly RacingMenuCurve LeaveLogoOpacityCurve;
        private readonly RacingMenuCurve LeavePressStartAlphaCurve;
        private readonly RacingMenuCurve AttractBlackCurve;
        private RacingMenuArt Art;
        private RacingMenuSounds Sounds;
        private Steps Step;
        private float StepTime;
        private float MaterialTime;
        /// <summary>
        /// The time since the screen first opened, until it opens the intro movie, or until the main menu stops the wait.
        /// </summary>
        private float AttractWaitTime;
        private bool IsAttractWaitStopped;
        private bool IsScreenAbove;

        public RacingTitleScreen()
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;

            IntroPictureAlphaCurve = new RacingMenuCurve().AddUserKey(0.01242f, 0f, 1.73716f).AddKey(0.50927f, 0.5f);
            IntroPressStartOpacityCurve = new RacingMenuCurve().AddKey(0.83255f, 0.0069f).AddKey(1.34728f, 1f);
            IntroPressStartAlphaCurve = new RacingMenuCurve().AddKey(0.83104f, 0f).AddKey(1.34652f, 1f);
            IntroCreditOpacityCurve = new RacingMenuCurve().AddKey(1.14218f, 0.0069f).AddKey(1.70791f, 0.6f);
            LeavePictureAlphaCurve = new RacingMenuCurve().AddKey(0f, 0.5f).AddKey(0.24795f, 0f);
            LeaveCreditOpacityCurve = new RacingMenuCurve().AddKey(0f, 0.6f).AddKey(0.25052f, 0f);
            LeaveLogoOpacityCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.24974f, 0f);
            LeavePressStartAlphaCurve = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.25052f, 0f);
            AttractBlackCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(1.25f, 1f);
            Step = Steps.Intro;
            StepTime = 0f;
            MaterialTime = 0f;
            AttractWaitTime = 0f;
            IsAttractWaitStopped = false;
            IsScreenAbove = false;
        }

        public override void Load()
        {
            Art = new RacingMenuArt(Content);
            RacingOptions Options = new RacingOptions();
            Options.LoadOptions();
            Sounds = new RacingMenuSounds();
            Sounds.ApplyVolumes(Options);
            Sounds.StartMenuMusic();
        }

        public override void Unload()
        {
            Sounds.Release();
            base.Unload();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsScreenAbove)
            {
                IsScreenAbove = false;
                Step = Steps.Intro;
                StepTime = 0f;
            }

            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Sounds.Update(DeltaTime);
            MaterialTime += DeltaTime;
            StepTime += DeltaTime;
            switch (Step)
            {
                case Steps.Intro:
                    UpdateIntro(DeltaTime);
                    break;

                case Steps.Leave:
                    if (StepTime >= LeavePressStartAlphaCurve.GetEndTime())
                    {
                        PushScreen(new RacingMainMenuScreen(Sounds, Art));
                        IsScreenAbove = true;
                    }
                    break;

                case Steps.AttractFade:
                    if (StepTime >= AttractBlackCurve.GetEndTime())
                    {
                        PushScreen(new RacingAttractScreen());
                        IsScreenAbove = true;
                    }
                    break;
            }
        }

        private void UpdateIntro(float DeltaTime)
        {
            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                IsAttractWaitStopped = true;
                Step = Steps.Leave;
                StepTime = 0f;
                return;
            }

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
                return;
            }

            if (IsAttractWaitStopped)
            {
                return;
            }

            AttractWaitTime += DeltaTime;
            if (AttractWaitTime >= AttractDelay)
            {
                IsAttractWaitStopped = true;
                Step = Steps.AttractFade;
                StepTime = 0f;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float PictureAlpha = IntroPictureAlphaCurve.GetValue(StepTime);
            float PressStartOpacity = IntroPressStartOpacityCurve.GetValue(StepTime) * IntroPressStartAlphaCurve.GetValue(StepTime);
            float CreditOpacity = IntroCreditOpacityCurve.GetValue(StepTime);
            float LogoOpacity = 1f;
            float BlackOpacity = 0f;
            if (Step == Steps.Leave)
            {
                PictureAlpha = LeavePictureAlphaCurve.GetValue(StepTime);
                PressStartOpacity = LeavePressStartAlphaCurve.GetValue(StepTime);
                CreditOpacity = LeaveCreditOpacityCurve.GetValue(StepTime);
                LogoOpacity = LeaveLogoOpacityCurve.GetValue(StepTime);
            }
            else if (Step == Steps.AttractFade)
            {
                PictureAlpha = 0.5f;
                PressStartOpacity = 1f;
                CreditOpacity = 0.6f;
                BlackOpacity = AttractBlackCurve.GetValue(StepTime);
            }

            g.End();
            Art.Begin(g, MaterialTime);

            Art.UseBackground();
            RacingMenuArt.DrawFaces(g, Art.sprBackgroundMetal, 0f, 0f, RacingMenuArt.ReferenceWidth, RacingMenuArt.ReferenceHeight, 0f);

            Art.UsePicture();
            Rectangle PictureSource = new Rectangle(0, 0, Art.sprTitlePicture.Width, Art.sprTitlePicture.Height);
            RacingMenuArt.DrawFaces(g, Art.sprTitlePicture, PictureSource, 0f, 0f, RacingMenuArt.ReferenceWidth, RacingMenuArt.ReferenceHeight, 0f, PictureAlpha);

            Art.UseText(RacingMenuTextMaterial.GlowPurpleFlash);
            float PressStartHeight = PressStartTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Vector2 PressStartCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, PressStartCentreY);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, PressStartText, PressStartCentre, PressStartHeight, Color.White * PressStartOpacity);

            Art.UsePicture();
            Rectangle CreditSource = new Rectangle(0, 0, Art.sprTitleCredit.Width, Art.sprTitleCredit.Height);
            RacingMenuArt.DrawFaces(g, Art.sprTitleCredit, CreditSource, CreditLeft, CreditTop, CreditRight, CreditBottom, 0f, CreditOpacity);
            Rectangle LogoSource = new Rectangle(0, 0, Art.sprTitleLogo.Width, Art.sprTitleLogo.Height);
            RacingMenuArt.DrawFaces(g, Art.sprTitleLogo, LogoSource, LogoLeft, LogoTop, LogoRight, LogoBottom, 0f, LogoOpacity);
            g.End();

            RacingMenuBlack.Draw(g, BlackOpacity);
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
