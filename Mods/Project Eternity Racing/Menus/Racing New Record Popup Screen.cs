using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pop-up of a new record over the race, the original's Fatal_UI_BestTimePopup and Fatal_UI_BestCPPopup: the black band opens from the middle
    /// of the screen as the end message's does, New Race Time Record! or New Combat Point Record! fades in centred on it at 0.7 of the regular font's
    /// cells, the scenes' HappyMessage in FISubHeaderLabel, stays about three seconds, then fades out as the band closes. The time record's pop-up
    /// opens the combat point record's when the race beat both; the last one fades to black and opens the lap times.
    /// </summary>
    public sealed class RacingNewRecordPopupScreen : GameScreen
    {
        private const float BlackFadeLength = 0.51953f;
        private const float BandCentre = 0.5f;
        private const float MessageTextScale = 0.7f;
        private const string RaceTimeRecordText = "New Race Time Record!";
        private const string CombatPointRecordText = "New Combat Point Record!";

        private readonly RacingRaceResults Results;
        /// <summary>
        /// The time record's pop-up, Fatal_UI_BestTimePopup, else the combat point record's, Fatal_UI_BestCPPopup.
        /// </summary>
        private readonly bool IsRaceTimeRecord;
        private readonly float InterpLength;
        /// <summary>
        /// HappyMessage's centre up and down, in shares of the screen's height.
        /// </summary>
        private readonly float MessageCentre;
        private readonly RacingMenuCurve BandHeightCurve;
        private readonly RacingMenuCurve MessageAlphaCurve;
        private readonly RacingMenuCurve MessageOpacityCurve;
        private readonly RacingMenuCurve BlackOpacityCurve;
        private readonly RacingMenuArt Art;
        private bool IsFadingToBlack;
        private float MaterialTime;
        private float InterpTime;

        public RacingNewRecordPopupScreen(RacingRaceResults Results, bool IsRaceTimeRecord)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Results = Results;
            Art = Results.Race.MenuArt;
            this.IsRaceTimeRecord = IsRaceTimeRecord;

            RacingMenuCurve OpeningBandHeightCurve = new RacingMenuCurve().AddKey(0.35958f, -0.1257f).AddUserKey(0.40724f, -0.0046f, 3.4945f);
            if (IsRaceTimeRecord)
            {
                InterpLength = 4.56938f;
                MessageCentre = (0.39333f + 0.6f) / 2f;
                BandHeightCurve = OpeningBandHeightCurve.AddConstantKey(0.61311f, 0.2139f, 0.1114f).AddKey(4.00484f, 0.2139f).AddKey(4.54296f, -0.0061f);
                MessageAlphaCurve = new RacingMenuCurve().AddKey(0.4859f, 0f).AddConstantKey(0.67678f, 1f, 0.5f).AddKey(3.77057f, 1f).AddKey(4.29117f, 0f);
                MessageOpacityCurve = new RacingMenuCurve().AddKey(0.48806f, -0.00399f).AddConstantKey(0.68161f, 1f, 0.502f).AddKey(3.78758f, 1f).AddKey(4.29083f, 0f);
            }
            else
            {
                InterpLength = 4.55929f;
                MessageCentre = (0.39333f + 0.61111f) / 2f;
                BandHeightCurve = OpeningBandHeightCurve.AddConstantKey(0.61311f, 0.2139f, 0.1114f).AddKey(3.98742f, 0.2139f).AddKey(4.52555f, -0.0061f);
                MessageAlphaCurve = new RacingMenuCurve().AddKey(0.4859f, 0f).AddConstantKey(0.67678f, 1f, 0.5f).AddKey(3.75316f, 1f).AddKey(4.27376f, 0f);
                MessageOpacityCurve = new RacingMenuCurve().AddKey(0.48806f, -0.00399f).AddConstantKey(0.68161f, 1f, 0.502f).AddKey(3.77017f, 1f).AddKey(4.27342f, 0f);
            }

            BlackOpacityCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.50259f, 1f);
            IsFadingToBlack = false;
            MaterialTime = 0f;
            InterpTime = 0f;
        }

        public override void Load()
        {
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            InterpTime += DeltaTime;
            Results.Sounds.Update(DeltaTime);

            if (IsFadingToBlack)
            {
                if (InterpTime >= BlackFadeLength)
                {
                    RemoveScreen(this);
                    PushScreen(new RacingLapResultsScreen(Results));
                }

                return;
            }

            if (InterpTime < InterpLength)
            {
                return;
            }

            if (IsRaceTimeRecord && Results.IsNewBestCombatPoints)
            {
                RemoveScreen(this);
                PushScreen(new RacingNewRecordPopupScreen(Results, false));
            }
            else
            {
                IsFadingToBlack = true;
                InterpTime = 0f;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            if (IsFadingToBlack)
            {
                RacingMenuBlack.Draw(g, BlackOpacityCurve.GetValue(InterpTime));
                g.Begin(SpriteSortMode.Deferred, null);
                return;
            }

            Art.Begin(g, MaterialTime);
            RacingPopupBand.DrawBlack(g, Art, BandCentre, BandHeightCurve.GetValue(InterpTime), 1f);

            float MessageAlpha = MathHelper.Clamp(MessageAlphaCurve.GetValue(InterpTime) * MessageOpacityCurve.GetValue(InterpTime), 0f, 1f);
            string MessageText = CombatPointRecordText;
            if (IsRaceTimeRecord)
            {
                MessageText = RaceTimeRecordText;
            }

            Art.UseText(RacingMenuTextMaterial.Plain);
            float MessageTextHeight = MessageTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Vector2 MessageTextCentre = new Vector2(RacingMenuArt.ReferenceWidth / 2f, MessageCentre * RacingMenuArt.ReferenceHeight);
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, MessageText, MessageTextCentre, MessageTextHeight, Color.White * MessageAlpha);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
