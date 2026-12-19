using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Sounds;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The credits, FI_UI_Credits: its scenes one after the other, from the credits file, each over the menus' lit metal background (BG_base) with
    /// CreditsBG_MAT added over it, its labels and pictures fading in and out on its names interpolation, then the next scene opens.
    /// The first scene opens on black, which fades away over 3 seconds, while the menus' music fades out over a second (FadeOutAllSounds); a second
    /// into that fade the credits' music starts, and 0.808 seconds after it the first names show. When the last scene's names are gone, the music
    /// fades out over 3 seconds while the screen fades to black, and the credits close and play the menus' music again (PlayMenuBGM). Watching them to the end makes them skippable for the rest of the game's run, FIGameSettings' m_bCreditsSkippable: cancel
    /// then fades the music out over a second and closes them once it is silent. The ending of the career sets them unskippable before playing them,
    /// and they close back to the title, as the original reloads the menus with the title under the credits.
    /// The scene's Continue label stays hidden in the original and is not drawn. Its right stick, once skippable, runs the unlockall cheat,
    /// which is not ported.
    /// </summary>
    public sealed class RacingCreditsScreen : GameScreen
    {
        private enum Steps { FadeFromBlack, Delay, Names, FadeToBlack }

        private const string CreditsIniPath = "Content/Racing/Racing Credits.ini";
        private const float BlackFadeLength = 2.99882f;
        private const float MusicStartTime = 0.99975f;
        private const float NamesDelay = 0.808f;
        private const float MusicEndFadeLength = 3f;
        private const float MusicSkipFadeLength = 1f;
        private const float MenuMusicFadeLength = 1f;
        private const float TitleTextScale = 0.5f;
        private const float NameTextScale = 0.7f;

        /// <summary>
        /// FIGameSettings' m_bCreditsSkippable, which lasts for the game's run.
        /// </summary>
        private static bool IsSkippable = false;

        private readonly RacingMenuSounds Sounds;
        private readonly bool IsCareerEnding;
        private readonly RacingMenuCurve FadeFromBlackCurve;
        private readonly RacingMenuCurve FadeToBlackCurve;
        private readonly List<RacingCreditsScene> ListScene;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private SpriteFont SmallFont;
        private string MusicCueName;
        private SoundCuePlayback Music;
        private Steps Step;
        private float StepTime;
        private int SceneIndex;
        private bool IsSkipping;

        public RacingCreditsScreen(RacingMenuSounds Sounds, RacingMenuArt Art, bool IsCareerEnding)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.IsCareerEnding = IsCareerEnding;
            FadeFromBlackCurve = new RacingMenuCurve().AddKey(0.005f, 1.04972f).AddKey(2.98882f, -0.00822f);
            FadeToBlackCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(2.99882f, 1.02804f);
            ListScene = new List<RacingCreditsScene>();
            Step = Steps.FadeFromBlack;
            StepTime = 0f;
            SceneIndex = 0;
            IsSkipping = false;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
            SmallFont = RaceHudArt.LoadSmallFont(Content);
            Sounds.FadeOutMenuMusic(MenuMusicFadeLength);

            IniFile CreditsIni = IniFile.ReadFromFile(CreditsIniPath);
            Dictionary<string, string> DicCreditsValueByField = CreditsIni.ReadHeader("Credits");
            MusicCueName = DicCreditsValueByField["MusicCue"];
            int SceneCount = int.Parse(DicCreditsValueByField["SceneCount"], CultureInfo.InvariantCulture);
            for (int S = 0; S < SceneCount; S++)
            {
                ListScene.Add(new RacingCreditsScene(Content, CreditsIni.ReadHeader("Scene " + S)));
            }

            if (IsCareerEnding)
            {
                IsSkippable = false;
            }
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            StepTime += DeltaTime;

            if (IsSkippable && !IsSkipping && InputHelper.InputCancelPressed())
            {
                IsSkipping = true;
                if (Music != null)
                {
                    Music.FadeOut(MusicSkipFadeLength, 0f);
                }
            }

            if (IsSkipping && (Music == null || !Music.IsActive))
            {
                CloseCredits();
                return;
            }

            switch (Step)
            {
                case Steps.FadeFromBlack:
                    if (Music == null && StepTime >= MusicStartTime)
                    {
                        Music = Sounds.PlayMusic(MusicCueName);
                    }

                    if (StepTime >= BlackFadeLength)
                    {
                        StartStep(Steps.Delay);
                    }
                    break;

                case Steps.Delay:
                    if (StepTime >= NamesDelay)
                    {
                        StartStep(Steps.Names);
                    }
                    break;

                case Steps.Names:
                    if (StepTime >= ListScene[SceneIndex].Length)
                    {
                        if (SceneIndex < ListScene.Count - 1)
                        {
                            ++SceneIndex;
                            StartStep(Steps.Names);
                        }
                        else
                        {
                            Music.FadeOut(MusicEndFadeLength, 0f);
                            StartStep(Steps.FadeToBlack);
                        }
                    }
                    break;

                case Steps.FadeToBlack:
                    if (StepTime >= FadeToBlackCurve.GetEndTime())
                    {
                        IsSkippable = true;
                        CloseCredits();
                    }
                    break;
            }
        }

        private void StartStep(Steps NextStep)
        {
            Step = NextStep;
            StepTime = 0f;
        }

        /// <summary>
        /// Closes the credits, back to the menu that played them, or for the career's ending, with every menu above the title.
        /// </summary>
        private void CloseCredits()
        {
            RemoveScreen(this);
            Sounds.StartMenuMusic();
            if (!IsCareerEnding)
            {
                return;
            }

            bool IsMainMenuRemoved = false;
            for (int S = 0; !IsMainMenuRemoved; S++)
            {
                GameScreen OpenScreen = ListGameScreen[S];
                IsMainMenuRemoved = OpenScreen is RacingMainMenuScreen;
                RemoveScreen(OpenScreen);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            RacingCreditsScene ActiveScene = ListScene[SceneIndex];
            float Opacity = 0f;
            if (Step == Steps.Names)
            {
                Opacity = ActiveScene.OpacityCurve.GetValue(StepTime);
            }

            g.End();
            Frame.DrawBackground(g);

            Art.UseCreditsBackground();
            RacingMenuArt.DrawFaces(g, Art.sprTitlePicture, 0f, 0f, RacingMenuArt.ReferenceWidth, RacingMenuArt.ReferenceHeight, 0f);

            Art.UsePicture();
            foreach (RacingCreditsImage ActiveImage in ActiveScene.ListImage)
            {
                Rectangle PictureSource = new Rectangle(0, 0, ActiveImage.sprPicture.Width, ActiveImage.sprPicture.Height);
                RacingMenuArt.DrawFaces(g, ActiveImage.sprPicture, PictureSource, ActiveImage.Left, ActiveImage.Top, ActiveImage.Right, ActiveImage.Bottom, 0f, Opacity);
            }

            foreach (RacingCreditsLabel ActiveLabel in ActiveScene.ListLabel)
            {
                DrawLabel(g, ActiveLabel, Opacity);
            }

            g.End();

            float BlackOpacity = 0f;
            if (Step == Steps.FadeFromBlack)
            {
                BlackOpacity = FadeFromBlackCurve.GetValue(StepTime);
            }
            else if (Step == Steps.FadeToBlack)
            {
                BlackOpacity = FadeToBlackCurve.GetValue(StepTime);
            }

            RacingMenuBlack.Draw(g, BlackOpacity);
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawLabel(CustomSpriteBatch g, RacingCreditsLabel ActiveLabel, float Opacity)
        {
            Color TextColor = Color.White * Opacity;
            switch (ActiveLabel.Style)
            {
                case RacingCreditsLabel.Styles.Title:
                    Art.UseText(RacingMenuTextMaterial.GlowPurple);
                    DrawLine(g, Art.RegularFont, ActiveLabel, ActiveLabel.Text, TitleTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont), TextColor);
                    break;

                case RacingCreditsLabel.Styles.Name:
                    Art.UseText(RacingMenuTextMaterial.Plain);
                    DrawLine(g, Art.RegularFont, ActiveLabel, ActiveLabel.Text, NameTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont), TextColor);
                    break;

                case RacingCreditsLabel.Styles.Legal:
                    Art.UseText(RacingMenuTextMaterial.Plain);
                    float LineHeight = RaceHudLayout.GetCellHeight(SmallFont);
                    List<string> ListLine = RaceHudLayout.GetListWrappedLine(SmallFont, ActiveLabel.Text, LineHeight, ActiveLabel.Width);
                    float LinesTop = ActiveLabel.Top + (ActiveLabel.Height - LineHeight * ListLine.Count) / 2f;
                    for (int L = 0; L < ListLine.Count; L++)
                    {
                        Vector2 LineCentre = new Vector2(ActiveLabel.Left + ActiveLabel.Width / 2f, LinesTop + LineHeight * (L + 0.5f));
                        RaceHudLayout.DrawCenteredText(g, SmallFont, ListLine[L], LineCentre, LineHeight, TextColor);
                    }
                    break;
            }
        }

        /// <summary>
        /// Draws one line in the label's box, left aligned or centred, centred on the box's height.
        /// </summary>
        private static void DrawLine(CustomSpriteBatch g, SpriteFont Font, RacingCreditsLabel ActiveLabel, string Text, float TextHeight, Color TextColor)
        {
            float LineTop = ActiveLabel.Top + (ActiveLabel.Height - TextHeight) / 2f;
            if (ActiveLabel.Alignment == RacingCreditsLabel.Alignments.Center)
            {
                Vector2 LineCentre = new Vector2(ActiveLabel.Left + ActiveLabel.Width / 2f, ActiveLabel.Top + ActiveLabel.Height / 2f);
                RaceHudLayout.DrawCenteredText(g, Font, Text, LineCentre, TextHeight, TextColor);
            }
            else
            {
                RaceHudLayout.DrawTopLeftText(g, Font, Text, new Vector2(ActiveLabel.Left, LineTop), TextHeight, TextColor);
            }
        }
    }
}
