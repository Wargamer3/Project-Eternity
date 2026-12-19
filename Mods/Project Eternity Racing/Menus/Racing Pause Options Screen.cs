using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pause menu's options, the original's FIPauseOptions: over the darkened screen and a tall band, OPTIONS glowing blue and a row per option,
    /// its label on the left glowing purple while its choice box on the right has the focus. Up and down move between the rows, left and right change
    /// the focused value; the volumes apply as they change. Back plays the closing, saves the options and gives the race's heads-up display its new
    /// settings, as DoSave and SetHUDDisplays do, then the pause menu comes back.
    /// </summary>
    public sealed class RacingPauseOptionsScreen : GameScreen
    {
        private const string TitleText = "OPTIONS";
        private const float TitleTextScale = 0.6f;
        private const float TitleCentre = 0.13472f;
        private const float BoxLeft = 731f;
        private const float BoxRight = 1027f;
        private const float BoxHeight = 35f;
        private const float BandCentre = 0.5f;

        private readonly RacingMap PausedRace;
        private readonly RaceSounds Sounds;
        private readonly RacingOptions Options;
        private readonly RacingMenuArt Art;
        private readonly RacingOptionRows Rows;
        private readonly RacingMenuButtonBar ButtonBar;
        private readonly RacingMenuCurve BackgroundAlphaCurve;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve BandOpacityCurve;
        private readonly RacingMenuCurve TextOpacityCurve;
        private readonly RacingPopupCloseInterp CloseInterp;
        private float MaterialTime;
        private float InterpTime;
        private bool IsClosing;

        public RacingPauseOptionsScreen(RacingMap PausedRace, RaceSounds Sounds, RacingOptions Options, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.PausedRace = PausedRace;
            this.Sounds = Sounds;
            this.Options = Options;
            this.Art = Art;

            Rows = new RacingOptionRows(Options);
            AddRow(RacingOptionChoices.Settings.MiniMap, "Minimap:", 261f, 171.5f);
            AddRow(RacingOptionChoices.Settings.Alerts, "Alerts:", 261f, 219.5f);
            AddRow(RacingOptionChoices.Settings.Speedometer, "Speedometer:", 261f, 267.5f);
            AddRow(RacingOptionChoices.Settings.OpponentLabels, "Opponent Labels:", 261f, 315.5f);
            AddRow(RacingOptionChoices.Settings.MusicVolume, "Music Volume:", 261f, 363.5f);
            AddRow(RacingOptionChoices.Settings.EffectsVolume, "Effects Volume:", 261f, 411.5f);
            AddRow(RacingOptionChoices.Settings.PitchControl, "Pitch Control:", 269f, 460.5f);
            AddRow(RacingOptionChoices.Settings.Vibration, "Vibration: ", 269f, 508.5f);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint, 0f, 588f, RacingMenuArt.ReferenceWidth, 652f, true);

            BackgroundAlphaCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 12.35888f).AddKey(0.18129f, 1f);
            BandHeightCurve = new RacingMenuCurve().AddKey(-0.04885f, -0.1257f).AddUserKey(-0.0012f, -0.0046f, 3.4945f).AddKey(0.40354f, 0.6359f);
            BandOpacityCurve = new RacingMenuCurve().AddKey(0.12489f, -0.00165f).AddKey(0.51824f, 1f);
            TextOpacityCurve = new RacingMenuCurve().AddKey(0.07962f, -0.00399f).AddKey(0.27318f, 1f);
            CloseInterp = new RacingPopupCloseInterp();
            MaterialTime = 0f;
            InterpTime = 0f;
            IsClosing = false;
        }

        /// <summary>
        /// A row's label, from its left and its top in pixels, and its choice box beside it at the same top.
        /// </summary>
        private void AddRow(RacingOptionChoices.Settings Setting, string Label, float LabelLeft, float Top)
        {
            Rows.AddRow(Setting, Label, LabelLeft, Top, BoxLeft, BoxRight, Top + BoxHeight);
        }

        public override void Load()
        {
            Sounds.PlayToPlayer(Sounds.Settings.PauseSound);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Sounds.UpdatePaused(DeltaTime);
            if (IsClosing)
            {
                if (InterpTime >= CloseInterp.GetEndTime())
                {
                    RemoveScreen(this);
                }

                return;
            }

            if (InputHelper.InputCancelPressed())
            {
                InputHelper.ResetState();
                Close();
            }
            else
            {
                UpdateRows();
            }
        }

        /// <summary>
        /// Up and down play the selection's up and down sounds; left plays its down sound and right its up sound, as the original's pause scenes do.
        /// A volume applies as it changes.
        /// </summary>
        private void UpdateRows()
        {
            int FocusDirection = Rows.UpdateFocus();
            if (FocusDirection != 0)
            {
                PlaySelectionSound(FocusDirection < 0);
                return;
            }

            int ValueDirection = Rows.UpdateValue();
            if (ValueDirection == 0)
            {
                return;
            }

            PlaySelectionSound(ValueDirection > 0);
            if (RacingOptionChoices.IsVolume(Rows.GetFocusedSetting()))
            {
                Sounds.ApplyVolumes(Options);
            }
        }

        private void PlaySelectionSound(bool IsUp)
        {
            if (IsUp)
            {
                Sounds.PlayToPlayer(Sounds.Settings.SelectionUpSound);
            }
            else
            {
                Sounds.PlayToPlayer(Sounds.Settings.SelectionDownSound);
            }
        }

        private void Close()
        {
            Options.SaveOptions();
            PausedRace.ApplyHudOptions();
            Sounds.PlayToPlayer(Sounds.Settings.UnpauseSound);
            IsClosing = true;
            InterpTime = 0f;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();

            float BackgroundAlpha = BackgroundAlphaCurve.GetValue(InterpTime);
            float BandAlpha = MathHelper.Clamp(BandOpacityCurve.GetValue(InterpTime), 0f, 1f);
            float BandHeight = BandHeightCurve.GetValue(InterpTime);
            float TextOpacity = TextOpacityCurve.GetValue(InterpTime);
            if (IsClosing)
            {
                BackgroundAlpha = CloseInterp.GetBackgroundAlpha(InterpTime);
                BandAlpha = CloseInterp.GetBandAlpha(InterpTime);
                BandHeight = BandHeightCurve.GetValue(BandHeightCurve.GetEndTime()) + CloseInterp.GetBandHeightOffset(InterpTime);
                TextOpacity = CloseInterp.GetTextOpacity(InterpTime);
            }

            TextOpacity = MathHelper.Clamp(TextOpacity, 0f, 1f);

            Art.DrawBackgroundOverlay(g, MaterialTime, BackgroundAlpha);
            Art.Begin(g, MaterialTime);
            RacingPopupBand.Draw(g, Art, BandCentre, BandHeight, BandAlpha);

            SpriteFont Font = Art.RegularFont;
            Art.UseText(RacingMenuTextMaterial.GlowBlue);
            Vector2 TitlePosition = new Vector2(RacingMenuArt.ReferenceWidth / 2f, TitleCentre * RacingMenuArt.ReferenceHeight);
            RaceHudLayout.DrawCenteredText(g, Font, TitleText, TitlePosition, TitleTextScale * RaceHudLayout.GetCellHeight(Font), Color.White * TextOpacity);

            Rows.Draw(g, Art, TextOpacity);

            ButtonBar.Draw(g, Art, TextOpacity);

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
