using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pop-up that waits for the second player, the original's Player2Join: the darkened background, the band and "Player 2 Press START"
    /// centred in it at half the regular font's cells, which open with the scene's interpolation. Start on a game pad joins the second player with
    /// that pad, as the original's GamepadIdHelper reads the pad that pressed it, then the pop-up closes and the split screen quick race opens, or in
    /// cup mode the split screen series' leagues, 07_DifficultySelect_Cup_Multiplayer, from the first player's career progress.
    /// The original takes any pad but the first player's; here the first player also has the keyboard, so the first pad may join too, and the
    /// first player keeps the keyboard alone. Cancel closes the pop-up. Both play the pause menus' close interpolation.
    /// </summary>
    public sealed class RacingSecondPlayerJoinScreen : GameScreen
    {
        /// <summary>
        /// What the second player's join opens: the split screen quick race or the split screen series' leagues.
        /// </summary>
        private enum Closings { OpenQuickRace, OpenSeriesLeagues }

        private const string PressStartText = "Player 2 Press START";
        private const float TextScale = 0.5f;
        private const float BandCentre = 0.5f;
        private const float TextCentre = 0.5f;

        private static readonly PlayerIndex[] ArrayPadIndex = new PlayerIndex[] { PlayerIndex.One, PlayerIndex.Two, PlayerIndex.Three, PlayerIndex.Four };

        private readonly RacingMenuSounds Sounds;
        private readonly Closings Closing;
        /// <summary>
        /// Only with OpenQuickRace.
        /// </summary>
        private readonly RacingQuickRaceSettings QuickRaceSettings;
        private readonly List<ControllerHelper> ListPad;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandAlphaCurve;
        private readonly RacingMenuCurve BandOpacityCurve;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve TextOpacityCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private readonly RacingMenuArt Art;
        private float MaterialTime;
        private float InterpTime;
        private bool IsClosing;
        private bool HasSecondPlayerJoined;
        private PlayerIndex SecondPlayerPadIndex;

        public RacingSecondPlayerJoinScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingQuickRaceSettings QuickRaceSettings)
            : this(Sounds, Art, Closings.OpenQuickRace, QuickRaceSettings)
        {
        }

        /// <summary>
        /// The join of the split screen series.
        /// </summary>
        public RacingSecondPlayerJoinScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : this(Sounds, Art, Closings.OpenSeriesLeagues, null)
        {
        }

        private RacingSecondPlayerJoinScreen(RacingMenuSounds Sounds, RacingMenuArt Art, Closings Closing, RacingQuickRaceSettings QuickRaceSettings)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Closing = Closing;
            this.QuickRaceSettings = QuickRaceSettings;

            ListPad = new List<ControllerHelper>();
            foreach (PlayerIndex PadIndex in ArrayPadIndex)
            {
                ListPad.Add(new ControllerHelper(PadIndex));
            }

            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 12.35888f).AddKey(0.18129f, 1f);
            BandAlphaCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.19183f, 1f);
            BandOpacityCurve = new RacingMenuCurve().AddKey(0.12489f, -0.00165f).AddKey(0.31824f, 1f);
            BandHeightCurve = new RacingMenuCurve().AddKey(-0.03806f, -0.1369f).AddUserKey(0.0096f, -0.0061f, 0.1661f).AddKey(0.21548f, 0.1953f);
            TextOpacityCurve = new RacingMenuCurve().AddKey(0.13642f, -0.00399f).AddKey(0.32997f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            InterpTime = 0f;
            IsClosing = false;
            HasSecondPlayerJoined = false;
            SecondPlayerPadIndex = PlayerIndex.Two;
        }

        public override void Load()
        {
            Sounds.PlaySceneOpened();
            foreach (ControllerHelper Pad in ListPad)
            {
                Pad.Update();
            }
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Sounds.Update(DeltaTime);
            foreach (ControllerHelper Pad in ListPad)
            {
                Pad.Update();
            }

            if (IsClosing)
            {
                UpdateClosing();
                return;
            }

            for (int P = 0; P < ListPad.Count; ++P)
            {
                if (ListPad[P].IsButtonReleased(Buttons.Start))
                {
                    SecondPlayerPadIndex = ArrayPadIndex[P];
                    HasSecondPlayerJoined = true;
                    Close();
                    return;
                }
            }

            if (InputHelper.InputCancelPressed())
            {
                Close();
            }
        }

        private void Close()
        {
            InputHelper.ResetState();
            Sounds.PlaySceneClosed();
            IsClosing = true;
            InterpTime = 0f;
        }

        /// <summary>
        /// Once the close interpolation has played, the pop-up leaves, for the split screen quick race or series when the second player joined.
        /// </summary>
        private void UpdateClosing()
        {
            if (InterpTime < CloseInterp.GetEndTime())
            {
                return;
            }

            RemoveScreen(this);
            if (!HasSecondPlayerJoined)
            {
                return;
            }

            switch (Closing)
            {
                case Closings.OpenQuickRace:
                    PushScreen(new RacingQuickRaceScreen(Sounds, Art, QuickRaceSettings, SecondPlayerPadIndex));
                    break;

                case Closings.OpenSeriesLeagues:
                    RacingCareerCatalog Catalog = new RacingCareerCatalog();
                    RacingCareerProgress Progress = new RacingCareerProgress();
                    Progress.LoadProgress(Catalog);
                    PushScreen(new RacingCareerLeagueScreen(Sounds, Art, Catalog, Progress, SecondPlayerPadIndex));
                    break;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float BackgroundAlpha = BackgroundAlphaCurve.GetValue(InterpTime);
            float BandAlpha = BandAlphaCurve.GetValue(InterpTime) * MathHelper.Clamp(BandOpacityCurve.GetValue(InterpTime), 0f, 1f);
            float BandHeight = BandHeightCurve.GetValue(InterpTime);
            float TextOpacity = TextOpacityCurve.GetValue(InterpTime);
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                TextOpacity = CloseInterp.GetTextOpacity(InterpTime);
            }

            g.End();
            Art.DrawBackgroundOverlay(g, MaterialTime, BackgroundAlpha);
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, BandAlpha);

            Art.UseText(RacingMenuTextMaterial.Plain);
            Vector2 TextPosition = new Vector2(RacingMenuArt.ReferenceWidth / 2f, TextCentre * RacingMenuArt.ReferenceHeight);
            float TextHeight = TextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, PressStartText, TextPosition, TextHeight, Color.White * MathHelper.Clamp(TextOpacity, 0f, 1f));
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
