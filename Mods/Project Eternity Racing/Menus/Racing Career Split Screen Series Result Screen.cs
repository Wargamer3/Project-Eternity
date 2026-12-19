using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The two players' series result the original shows as it loads the podium of a split screen series, its loading screen 16_SeriesResult_2p:
    /// the menu's metal background, then for each player, the first on the left and the second on the right, the series rank with its suffix,
    /// the name in Text_Glow_Blue or Text_Glow_Red, the combat champion's line under the name, and one line per event, Event N: at 0.5 of the
    /// regular font's cells centred in its label and the player's place in that event aligned right in its own, in the rank's colour. The first
    /// player's combat line is centred and the second's starts at its label's left, as the second's label has no centred alignment.
    /// The podium loads at once here, so the screen waits under Press A to continue, the scene's Continue label, instead of its Loading icon.
    /// </summary>
    public sealed class RacingCareerSplitScreenSeriesResultScreen : GameScreen
    {
        private const float EventTextScale = 0.5f;
        private const float ContinueTextScale = 0.4f;
        private const float RankCentreY = (0.16348f + 0.30617f) / 2f * RacingMenuArt.ReferenceHeight;
        /// <summary>
        /// NumberSuffix is 60 by 31.57 pixels from its top left.
        /// </summary>
        private const float SuffixWidth = 60f;
        private const float SuffixCentreY = 138.7052f + 31.57016f / 2f;
        private const float NameCentreY = (0.31667f + 0.40556f) / 2f * RacingMenuArt.ReferenceHeight;
        private const int CombatTop = (int)(0.37778f * RacingMenuArt.ReferenceHeight);
        private const int CombatHeight = 40;
        private const int CombatWidth = 436;
        /// <summary>
        /// The combat lines dock on their player's name, 436 pixels wide.
        /// </summary>
        private const int FirstCombatLeft = 127;
        private const int SecondCombatLeft = 721;

        private static readonly float[] ArrayFirstEventTop = new float[] { 0.5469f, 0.60106f, 0.65523f, 0.71217f };
        private static readonly float[] ArrayFirstEventBottom = new float[] { 0.61356f, 0.66773f, 0.7219f, 0.77884f };
        private static readonly float[] ArraySecondEventTop = new float[] { 0.54583f, 0.6f, 0.65417f, 0.71111f };
        private static readonly float[] ArraySecondEventBottom = new float[] { 0.6125f, 0.66667f, 0.72083f, 0.77778f };
        private static readonly Rectangle ContinueBox = new Rectangle(0, (int)(0.86805f * RacingMenuArt.ReferenceHeight), (int)RacingMenuArt.ReferenceWidth, (int)(0.0389f * RacingMenuArt.ReferenceHeight));

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerSeriesRun SeriesRun;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;

        public RacingCareerSplitScreenSeriesResultScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.SeriesRun = SeriesRun;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            InputHelper.ResetState();
            Sounds.PlaySceneOpened();
            RemoveScreen(this);
            PushScreen(new RacingCareerPodiumScreen(Sounds, Art, SeriesRun));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.DrawBackground(g);

            RacingCareerSeriesPlayer FirstPlayer = SeriesRun.ListLocalPlayer[0];
            RacingCareerSeriesPlayer SecondPlayer = SeriesRun.ListLocalPlayer[1];
            DrawRankAndName(g, FirstPlayer, 0.21059f, 0.30278f, 359.55774f, (0.09922f + 0.43984f) / 2f, RacingMenuTextMaterial.GlowBlue);
            DrawRankAndName(g, SecondPlayer, 0.67934f, 0.77153f, 959.55841f, (0.56328f + 0.90391f) / 2f, RacingMenuTextMaterial.GlowRed);

            if (SeriesRun.HasMostCombatPoints(FirstPlayer.Pilot))
            {
                RacingRankBadge.DrawCombatChampionLine(g, Art, new Rectangle(FirstCombatLeft, CombatTop, CombatWidth, CombatHeight), 1f);
            }

            if (SeriesRun.HasMostCombatPoints(SecondPlayer.Pilot))
            {
                RacingRankBadge.DrawLeftAlignedCombatChampionLine(g, Art, new Rectangle(SecondCombatLeft, CombatTop, CombatWidth, CombatHeight), 1f);
            }

            DrawEventLines(g, FirstPlayer, 0.10742f, 0.32383f, 0.43164f, ArrayFirstEventTop, ArrayFirstEventBottom);
            DrawEventLines(g, SecondPlayer, 0.57149f, 0.78789f, 0.8957f, ArraySecondEventTop, ArraySecondEventBottom);

            float ContinueTextHeight = ContinueTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Vector4 ButtonA = RacingMenuButtonHint.ButtonACoordinates;
            RacingMenuIconLine.Draw(g, Art, Art.sprControllerButtons, ButtonA, "Press", "to continue", ContinueBox, ContinueTextHeight, RacingMenuTextMaterial.Plain, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        /// <summary>
        /// The player's RaceRank, between its left and right in shares of the screen's width, its NumberSuffix from its left in pixels, and its name
        /// centred on its share of the screen's width.
        /// </summary>
        private void DrawRankAndName(CustomSpriteBatch g, RacingCareerSeriesPlayer SeriesPlayer, float RankLeft, float RankRight, float SuffixLeft, float NameCentreX,
            RacingMenuTextMaterial NameMaterial)
        {
            Vector2 RankCentre = new Vector2((RankLeft + RankRight) / 2f * RacingMenuArt.ReferenceWidth, RankCentreY);
            Vector2 SuffixCentre = new Vector2(SuffixLeft + SuffixWidth / 2f, SuffixCentreY);
            RacingRankBadge.DrawRankAt(g, Art, RankCentre, SuffixCentre, SeriesRun.GetPlayerRank(SeriesPlayer), 1f);

            Vector2 NameCentre = new Vector2(NameCentreX * RacingMenuArt.ReferenceWidth, NameCentreY);
            RacingRankBadge.DrawNameAt(g, Art, NameCentre, SeriesPlayer.PilotName, NameMaterial, 1f);
        }

        /// <summary>
        /// Event N: centred between the label's left and right and the player's place aligned right, in shares of the screen's width.
        /// </summary>
        private void DrawEventLines(CustomSpriteBatch g, RacingCareerSeriesPlayer SeriesPlayer, float LabelLeft, float LabelRight, float PlaceRight, float[] ArrayLabelTop,
            float[] ArrayLabelBottom)
        {
            float EventTextHeight = EventTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            for (int E = 0; E < SeriesPlayer.ListEventPlace.Count; ++E)
            {
                int EventPlace = SeriesPlayer.ListEventPlace[E];
                float LabelCentreY = (ArrayLabelTop[E] + ArrayLabelBottom[E]) / 2f * RacingMenuArt.ReferenceHeight;
                float PlaceCentreY = (ArrayFirstEventTop[E] + ArrayFirstEventBottom[E]) / 2f * RacingMenuArt.ReferenceHeight;
                Vector2 LabelCentre = new Vector2((LabelLeft + LabelRight) / 2f * RacingMenuArt.ReferenceWidth, LabelCentreY);
                Art.UseText(RacingMenuTextMaterial.Plain);
                RaceHudLayout.DrawCenteredText(g, Art.RegularFont, "Event " + (E + 1) + ":", LabelCentre, EventTextHeight, Color.White);
                Art.UseText(RacingRankBadge.GetRankMaterial(EventPlace));
                RaceHudLayout.DrawRightAlignedText(g, Art.RegularFont, EventPlace.ToString(), new Vector2(PlaceRight * RacingMenuArt.ReferenceWidth, PlaceCentreY), EventTextHeight, Color.White);
            }
        }
    }
}
