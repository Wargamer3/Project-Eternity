using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The message over the race as the player's race ends, the original's Fatal_UI_EndMessage. After MessageDelay seconds, its Interp_5 opens
    /// the black band, fade_black_Mat, from the middle of the screen, then fades in the player's place in Numbers_wide with its suffix, in Text_Glow_Gold,
    /// Silver or Bronze for the first three, or Forfeited or Eliminated! at 0.6 of the regular font's cells for a player who gave up or was knocked out.
    /// The race's end sounds, played by the race, start with it. When Interp_5 ends, a finished race closes the band and the place with Interp_0 and
    /// opens the record pop-up when the race beat the best race time or combat points, or fades to black and opens the lap times.
    /// A race given up or lost fades to black from the band and opens the race standings.
    /// </summary>
    public sealed class RacingRaceEndMessageScreen : GameScreen
    {
        private enum Steps { Message, Leave, BlackFade }

        /// <summary>
        /// The scene's Delay before Interp_5.
        /// </summary>
        private const float MessageDelay = 1.2f;
        /// <summary>
        /// Interp_5's Unhide_fade event, which shows the band and the place or the message.
        /// </summary>
        private const float UnhideTime = 0.3f;
        private const float MessageInterpLength = 3.49133f;
        private const float LeaveInterpLength = 0.77447f;
        private const float BlackFadeLength = 0.51953f;
        private const float BandCentre = 0.5f;
        private const float MessageTextScale = 0.6f;
        private const float MessageColour = 0.9658f;
        private const string ForfeitedText = "Forfeited";
        private const string EliminatedText = "Eliminated!";

        private static readonly Vector2 RankCentre = new Vector2((0.43836f + 0.51672f) / 2f * RacingMenuArt.ReferenceWidth, (0.41151f + 0.5479f) / 2f * RacingMenuArt.ReferenceHeight);
        private static readonly Vector2 SuffixCentre = new Vector2((0.51047f + 0.5593f) / 2f * RacingMenuArt.ReferenceWidth, (0.44099f + 0.4887f) / 2f * RacingMenuArt.ReferenceHeight);
        private static readonly Vector2 MessageCentre = new Vector2((0.00196f + 0.99803f) / 2f * RacingMenuArt.ReferenceWidth, (0.46867f + 0.53133f) / 2f * RacingMenuArt.ReferenceHeight);

        private readonly RacingRaceResults Results;
        private readonly RacingMenuCurve MessageBandHeightCurve;
        private readonly RacingMenuCurve MessageTitleAlphaCurve;
        private readonly RacingMenuCurve MessageTitleOpacityCurve;
        private readonly RacingMenuCurve LeaveBandHeightCurve;
        private readonly RacingMenuCurve LeaveTitleAlphaCurve;
        private readonly RacingMenuCurve LeaveTitleOpacityCurve;
        private readonly RacingMenuCurve BlackOpacityCurve;
        private readonly RacingMenuArt Art;
        private Steps Step;
        private float MaterialTime;
        private float StepTime;

        public RacingRaceEndMessageScreen(RacingRaceResults Results)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Results = Results;
            Art = Results.Race.MenuArt;

            MessageBandHeightCurve = new RacingMenuCurve().AddKey(0.35958f, -0.1257f).AddUserKey(0.40724f, -0.0046f, 3.4945f).AddConstantKey(0.61311f, 0.2139f, 0.1114f);
            MessageTitleAlphaCurve = new RacingMenuCurve().AddKey(0.48589f, 0f).AddConstantKey(0.67678f, 1f, 0.5f);
            MessageTitleOpacityCurve = new RacingMenuCurve().AddKey(0.48806f, -0.00399f).AddConstantKey(0.68161f, 1f, 0.502f);
            LeaveBandHeightCurve = new RacingMenuCurve().AddKey(0.23266f, 0.2139f).AddKey(0.77078f, -0.0061f);
            LeaveTitleAlphaCurve = new RacingMenuCurve().AddKey(-0.00161f, 1f).AddKey(0.51899f, 0f);
            LeaveTitleOpacityCurve = new RacingMenuCurve().AddKey(0.0154f, 1f).AddKey(0.51865f, 0f);
            BlackOpacityCurve = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.50259f, 1f);
            Step = Steps.Message;
            MaterialTime = 0f;
            StepTime = -MessageDelay;
        }

        public override void Load()
        {
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            MaterialTime += DeltaTime;
            StepTime += DeltaTime;
            Results.Sounds.Update(DeltaTime);

            switch (Step)
            {
                case Steps.Message:
                    if (StepTime >= MessageInterpLength)
                    {
                        if (HasFinishedRace())
                        {
                            Step = Steps.Leave;
                        }
                        else
                        {
                            Step = Steps.BlackFade;
                        }

                        StepTime = 0f;
                    }
                    break;

                case Steps.Leave:
                    if (StepTime >= LeaveInterpLength)
                    {
                        if (Results.IsNewBestRaceTime || Results.IsNewBestCombatPoints)
                        {
                            RemoveScreen(this);
                            PushScreen(new RacingNewRecordPopupScreen(Results, Results.IsNewBestRaceTime));
                        }
                        else
                        {
                            Step = Steps.BlackFade;
                            StepTime = 0f;
                        }
                    }
                    break;

                case Steps.BlackFade:
                    if (StepTime >= BlackFadeLength)
                    {
                        RemoveScreen(this);
                        if (HasFinishedRace())
                        {
                            PushScreen(new RacingLapResultsScreen(Results));
                        }
                        else
                        {
                            PushScreen(new RacingRaceStandingsScreen(Results));
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// The player crossed the finish line, neither giving up the race nor knocked out of it.
        /// </summary>
        private bool HasFinishedRace()
        {
            return !Results.PlayerProgress.IsKnockedOut && !Results.PlayerProgress.HasForfeited;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Art.Begin(g, MaterialTime);

            float BandHeight = -1f;
            float TitleAlpha = 0f;
            if (Step == Steps.Leave)
            {
                BandHeight = LeaveBandHeightCurve.GetValue(StepTime);
                TitleAlpha = LeaveTitleAlphaCurve.GetValue(StepTime) * LeaveTitleOpacityCurve.GetValue(StepTime);
            }
            else if (Step == Steps.BlackFade)
            {
                if (!HasFinishedRace())
                {
                    BandHeight = MessageBandHeightCurve.GetValue(MessageInterpLength);
                    TitleAlpha = 1f;
                }
            }
            else if (StepTime >= UnhideTime)
            {
                BandHeight = MessageBandHeightCurve.GetValue(StepTime);
                TitleAlpha = MessageTitleAlphaCurve.GetValue(StepTime) * MessageTitleOpacityCurve.GetValue(StepTime);
            }

            RacingPopupBand.DrawBlack(g, Art, BandCentre, BandHeight, 1f);
            TitleAlpha = MathHelper.Clamp(TitleAlpha, 0f, 1f);
            if (TitleAlpha > 0f)
            {
                DrawTitle(g, TitleAlpha);
            }

            g.End();
            if (Step == Steps.BlackFade)
            {
                RacingMenuBlack.Draw(g, BlackOpacityCurve.GetValue(StepTime));
            }

            g.Begin(SpriteSortMode.Deferred, null);
        }

        /// <summary>
        /// The player's place with its suffix, or the message of a race given up or lost.
        /// </summary>
        private void DrawTitle(CustomSpriteBatch g, float TitleAlpha)
        {
            if (HasFinishedRace())
            {
                RacingRankBadge.DrawRankAt(g, Art, RankCentre, SuffixCentre, Results.PlayerProgress.Rank, TitleAlpha);
                return;
            }

            string MessageText = EliminatedText;
            if (Results.PlayerProgress.HasForfeited)
            {
                MessageText = ForfeitedText;
            }

            Art.UseText(RacingMenuTextMaterial.Plain);
            float MessageTextHeight = MessageTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Color MessageTextColor = new Color(MessageColour, MessageColour, MessageColour) * TitleAlpha;
            RaceHudLayout.DrawCenteredText(g, Art.RegularFont, MessageText, MessageCentre, MessageTextHeight, MessageTextColor);
        }
    }
}
